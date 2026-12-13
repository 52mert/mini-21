import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';

function loadMini21() {
  const code = fs.readFileSync(path.resolve('wwwroot/app.js'), 'utf8');
  const host = {};
  const runner = new Function(
    'window',
    'document',
    'globalThis',
    code
  );
  runner(undefined, undefined, host);
  return host.Mini21;
}

test('status mapping matches Turkish labels from brief', () => {
  const Mini21 = loadMini21();
  assert.equal(Mini21.getStatusLabel('Playing'), 'Devam ediyor');
  assert.equal(Mini21.getStatusLabel('Won'), 'Kazandın');
  assert.equal(Mini21.getStatusLabel('Lost'), 'Kaybettin');
  assert.equal(Mini21.getStatusLabel('Draw'), 'Berabere');
  assert.equal(Mini21.getStatusLabel('Stopped'), 'Durduruldu');
});

test('demo mode activates only when ?demo=1 is explicitly set', () => {
  const Mini21 = loadMini21();
  assert.equal(Mini21.isDemoModeFromSearch(''), false);
  assert.equal(Mini21.isDemoModeFromSearch('?demo=0'), false);
  assert.equal(Mini21.isDemoModeFromSearch('?demo=true'), false);
  assert.equal(Mini21.isDemoModeFromSearch('?demo=1'), true);
  assert.equal(Mini21.isDemoModeFromSearch('?foo=bar&demo=1'), true);
});

test('demo API follows Mini 21 rules: 0 start, 1-10 draw, Won at 21, Lost > 21, Stopped on stop', async () => {
  const Mini21 = loadMini21();
  // Deterministic draws: 10 (0.95 -> 10), 10 (0.95 -> 10), 1 (0.0 -> 1) => 21 Won
  const sequence = [0.95, 0.95, 0.0, 0.95, 0.95, 0.5];
  let idx = 0;
  const demo = Mini21.createDemoApiClient({
    randomFn: () => sequence[idx++],
  });

  const g1 = await demo.createGame();
  assert.deepEqual(g1, { gameId: 1, score: 0, status: 'Playing' });

  const g1d1 = await demo.drawNumber(1);
  assert.deepEqual(g1d1, { gameId: 1, score: 10, status: 'Playing' });

  const g1d2 = await demo.drawNumber(1);
  assert.deepEqual(g1d2, { gameId: 1, score: 20, status: 'Playing' });

  const g1d3 = await demo.drawNumber(1);
  assert.deepEqual(g1d3, { gameId: 1, score: 21, status: 'Won' });

  // Drawing after Won must fail
  await assert.rejects(() => demo.drawNumber(1), /sona erdi/i);

  // Game 2: 10 + 10 + 6 = 26 => Lost
  const g2 = await demo.createGame();
  assert.deepEqual(g2, { gameId: 2, score: 0, status: 'Playing' });
  await demo.drawNumber(2);
  await demo.drawNumber(2);
  const g2Lost = await demo.drawNumber(2);
  assert.deepEqual(g2Lost, { gameId: 2, score: 26, status: 'Lost' });

  // Game 3: stop at 0 => Stopped
  const g3 = await demo.createGame();
  const g3Stopped = await demo.stopGame(g3.gameId);
  assert.deepEqual(g3Stopped, { gameId: 3, score: 0, status: 'Stopped' });

  const history = await demo.getGames();
  assert.equal(history.length, 3);
  assert.equal(history[0].gameId, 3);
  assert.equal(history[2].gameId, 1);
});

test('real API uses exact relative routes, no POST body, and extracts detail on HTTP error', async () => {
  const Mini21 = loadMini21();
  const calls = [];

  const mockFetch = async (url, init) => {
    calls.push({ url, init });
    if (url === '/api/games' && init.method === 'POST') {
      return {
        ok: true,
        status: 200,
        headers: { get: () => 'application/json' },
        text: async () => JSON.stringify({ oyunId: 7, score: 12, status1: 'Playing' }),
      };
    }
    if (url === '/api/games/7/draw-card' && init.method === 'POST') {
      return {
        ok: false,
        status: 400,
        headers: { get: () => 'application/problem+json' },
        text: async () => JSON.stringify({ title: 'Bad Request', detail: 'Oyun zaten bitti.' }),
      };
    }
    if (url === '/api/games/7/detaygetir' && init.method === 'GET') {
      return {
        ok: true,
        text: async () => JSON.stringify({
          oyunId: 7, score: 12, status1: 'Playing', masaGorunenSkoru: 6,
          kartlar: [{ isFaceDown: true, isDealer: true, cardValue: null }]
        }),
      };
    }
    if (url === '/api/games/7/stop' && init.method === 'POST') {
      return {
        ok: false,
        status: 500,
        headers: { get: () => 'text/plain' },
        text: async () => 'Internal Server Error',
      };
    }
    if (url === '/api/games' && init.method === 'GET') {
      return {
        ok: true,
        status: 200,
        headers: { get: () => 'application/json' },
        text: async () => JSON.stringify([{ gameId: 7, score: 0, status: 'Playing' }]),
      };
    }
    throw new Error('Unexpected URL: ' + url);
  };

  const api = Mini21.createRealApiClient(mockFetch);

  const created = await api.createGame();
  assert.equal(created.score, 12);
  assert.equal(created.dealerScore, 6);
  assert.equal(created.cards[0].cardValue, null);
  assert.equal(calls[0].url, '/api/games');
  assert.equal(calls[0].init.method, 'POST');
  assert.equal(calls[0].init.body, undefined);

  await assert.rejects(() => api.drawNumber(7), (err) => {
    assert.equal(err.message, 'Oyun zaten bitti.');
    return true;
  });

  await assert.rejects(() => api.stopGame(7), (err) => {
    assert.match(err.message, /HTTP 500/);
    return true;
  });

  const list = await api.getGames();
  assert.equal(list.length, 1);
  assert.equal(list[0].gameId, 7);
});

test('controller preserves last successful game on action failure and on post-action history failure', async () => {
  const Mini21 = loadMini21();
  let failHistory = false;
  let failDraw = false;
  let score = 0;

  const stubApi = {
    mode: 'real',
    async getGames() {
      if (failHistory) {
        throw new Error('Veritabanına erişilemedi.');
      }
      return [{ gameId: 1, score, status: 'Playing' }];
    },
    async createGame() {
      score = 0;
      return { gameId: 1, score: 0, status: 'Playing' };
    },
    async drawNumber() {
      if (failDraw) {
        throw new Error('Geçici sunucu hatası.');
      }
      score += 8;
      return { gameId: 1, score, status: 'Playing' };
    },
    async stopGame() {
      return { gameId: 1, score, status: 'Stopped' };
    },
  };

  const controller = Mini21.createController(stubApi, () => {});
  await controller.startNewGame();
  assert.deepEqual(controller.getState().currentGame, {
    gameId: 1,
    score: 0,
    status: 'Playing',
  });

  // Draw succeeds, then history refresh fails: game score MUST remain updated (8) and historyError shown
  failHistory = true;
  await controller.draw();
  let st = controller.getState();
  assert.deepEqual(st.currentGame, { gameId: 1, score: 8, status: 'Playing' });
  assert.equal(st.gameError, '');
  assert.match(st.historyError, /geçmiş yenilenemedi/i);
  assert.match(st.historyError, /Veritabanına erişilemedi/);

  // Next draw fails: last successful game (score 8) MUST remain intact and gameError shown
  failDraw = true;
  await controller.draw();
  st = controller.getState();
  assert.deepEqual(st.currentGame, { gameId: 1, score: 8, status: 'Playing' });
  assert.equal(st.gameError, 'Geçici sunucu hatası.');
});

test('controller prevents overlapping concurrent action requests', async () => {
  const Mini21 = loadMini21();
  let createCalls = 0;
  let resolveFirst;

  const slowApi = {
    mode: 'real',
    async getGames() {
      return [{ gameId: 1, score: 0, status: 'Playing' }];
    },
    createGame() {
      createCalls += 1;
      return new Promise((resolve) => {
        resolveFirst = resolve;
      });
    },
    async drawNumber() {
      return { gameId: 1, score: 5, status: 'Playing' };
    },
    async stopGame() {
      return { gameId: 1, score: 5, status: 'Stopped' };
    },
  };

  const controller = Mini21.createController(slowApi, () => {});
  const p1 = controller.startNewGame();
  const p2 = controller.startNewGame();

  assert.equal(createCalls, 1);
  assert.equal(await p2, false);

  resolveFirst({ gameId: 1, score: 0, status: 'Playing' });
  assert.equal(await p1, true);
  assert.equal(controller.getState().isActionBusy, false);
});

test('wwwroot static files stay in sync with root/public preview files', () => {
  assert.equal(
    fs.readFileSync('index.html', 'utf8'),
    fs.readFileSync('wwwroot/index.html', 'utf8')
  );
  assert.equal(
    fs.readFileSync('public/styles.css', 'utf8'),
    fs.readFileSync('wwwroot/styles.css', 'utf8')
  );
  assert.equal(
    fs.readFileSync('public/app.js', 'utf8'),
    fs.readFileSync('wwwroot/app.js', 'utf8')
  );
});

test('new hand, draw, stop and history selection read the current hand from the API', async () => {
  const Mini21 = loadMini21();
  const calls = [];
  const hand = {
    oyunId: 42, status1: 'Playing', score: 12, masaGorunenSkoru: 8,
    kartlar: [{ isDealer: true, isFaceDown: true, cardValue: null }],
  };
  const api = Mini21.createRealApiClient(async (url, { method }) => {
    calls.push(method + ' ' + url);
    if (url.endsWith('/draw-card')) hand.score = 18;
    if (url.endsWith('/stop')) {
      hand.status1 = 'Draw';
      hand.masaGorunenSkoru = 18;
      hand.kartlar[0] = { isDealer: true, isFaceDown: false, cardValue: 10 };
    }
    if (method === 'POST') {
      return Response.json(url === '/api/games' ? { ...hand, kartlar: [] } : 'Tamam');
    }
    return Response.json(url === '/api/games' ? [hand] : hand);
  });
  const controller = Mini21.createController(api);
  await controller.startNewGame();
  assert.equal(controller.getState().currentGame.cards[0].cardValue, null);
  await controller.draw();
  assert.equal(controller.getState().currentGame.score, 18);
  await controller.stop();
  assert.equal(controller.getState().currentGame.status, 'Draw');
  assert.equal(controller.getState().currentGame.cards[0].cardValue, 10);
  assert.equal(await controller.draw(), false);
  await controller.showGame(42);
  assert.deepEqual(calls, [
    'POST /api/games', 'GET /api/games/42/detaygetir', 'GET /api/games',
    'POST /api/games/42/draw-card', 'GET /api/games/42/detaygetir', 'GET /api/games',
    'POST /api/games/42/stop', 'GET /api/games/42/detaygetir', 'GET /api/games',
    'GET /api/games/42/detaygetir',
  ]);
});
