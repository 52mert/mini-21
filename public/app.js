(function (global) {
  'use strict';

  var TARGET_SCORE = 21;

  var STATUS_LABELS = {
    Playing: 'Devam ediyor',
    Won: 'Kazandın',
    Lost: '21’i geçtin',
    Stopped: 'Durduruldu',
  };

  function getStatusLabel(status) {
    if (status && Object.prototype.hasOwnProperty.call(STATUS_LABELS, status)) {
      return STATUS_LABELS[status];
    }
    return 'Oyun bekleniyor';
  }

  function isGamePlaying(game) {
    return Boolean(game && game.status === 'Playing');
  }

  function isDemoModeFromSearch(search) {
    var params = new URLSearchParams(search || '');
    return params.get('demo') === '1';
  }

  function normalizeGame(raw) {
    if (!raw || typeof raw !== 'object') {
      throw new Error('Sunucudan geçerli oyun verisi alınamadı.');
    }
    var gameId = Number(raw.gameId);
    var score = Number(raw.score);
    var status = String(raw.status || '');

    if (!Number.isFinite(gameId) || !Number.isFinite(score) || !STATUS_LABELS[status]) {
      throw new Error('Sunucudan beklenen biçimde oyun verisi dönmedi.');
    }

    return {
      gameId: gameId,
      score: score,
      status: status,
    };
  }

  function normalizeGameList(raw) {
    if (!Array.isArray(raw)) {
      throw new Error('Oyun geçmişi geçerli bir liste olarak alınamadı.');
    }
    return raw.map(normalizeGame);
  }

  async function extractHttpErrorMessage(response, fallbackMessage) {
    var contentType = (response.headers && response.headers.get('content-type')) || '';
    var text = '';

    try {
      text = await response.text();
    } catch (_) {
      return fallbackMessage;
    }

    if (text) {
      var trimmed = text.trim();
      var looksLikeJson =
        contentType.toLowerCase().indexOf('json') !== -1 ||
        trimmed.charAt(0) === '{' ||
        trimmed.charAt(0) === '[';

      if (looksLikeJson) {
        try {
          var parsed = JSON.parse(trimmed);
          if (parsed && typeof parsed.detail === 'string' && parsed.detail.trim()) {
            return parsed.detail.trim();
          }
        } catch (_) {
          // JSON çözülemezse genel hata mesajına dön.
        }
      }
    }

    return fallbackMessage;
  }

  function createRealApiClient(fetchImpl) {
    var fetcher = fetchImpl || global.fetch.bind(global);

    async function requestJson(url, method, fallbackError) {
      var response;
      try {
        response = await fetcher(url, {
          method: method,
          headers: {
            Accept: 'application/json',
          },
        });
      } catch (_) {
        throw new Error('Sunucuya bağlanılamadı. Bağlantıyı kontrol edip tekrar dene.');
      }

      if (!response.ok) {
        var baseMessage = fallbackError.replace(/\.$/, '');
        var detail = await extractHttpErrorMessage(
          response,
          baseMessage + ' (HTTP ' + response.status + ').'
        );
        throw new Error(detail);
      }

      var rawText;
      try {
        rawText = await response.text();
      } catch (_) {
        throw new Error(fallbackError);
      }

      if (!rawText || !rawText.trim()) {
        throw new Error(fallbackError);
      }

      try {
        return JSON.parse(rawText);
      } catch (_) {
        throw new Error(fallbackError);
      }
    }

    return {
      mode: 'real',
      async getGames() {
        var data = await requestJson(
          '/api/games',
          'GET',
          'Oyun geçmişi yüklenemedi.'
        );
        return normalizeGameList(data);
      },
      async createGame() {
        var data = await requestJson(
          '/api/games',
          'POST',
          'Yeni oyun başlatılamadı.'
        );
        return normalizeGame(data);
      },
      async drawNumber(gameId) {
        var encodedId = encodeURIComponent(String(gameId));
        var data = await requestJson(
          '/api/games/' + encodedId + '/draw',
          'POST',
          'Sayı çekme işlemi başarısız oldu.'
        );
        return normalizeGame(data);
      },
      async stopGame(gameId) {
        var encodedId = encodeURIComponent(String(gameId));
        var data = await requestJson(
          '/api/games/' + encodedId + '/stop',
          'POST',
          'Oyunu durdurma işlemi başarısız oldu.'
        );
        return normalizeGame(data);
      },
    };
  }

  function createDemoApiClient(options) {
    var opts = options || {};
    var randomFn = typeof opts.randomFn === 'function' ? opts.randomFn : Math.random;
    var games = [];
    var nextId = 1;

    function cloneGame(game) {
      return {
        gameId: game.gameId,
        score: game.score,
        status: game.status,
      };
    }

    function findGameOrThrow(gameId) {
      var idNum = Number(gameId);
      for (var i = 0; i < games.length; i += 1) {
        if (games[i].gameId === idNum) {
          return games[i];
        }
      }
      throw new Error('Seçili oyun bulunamadı.');
    }

    return {
      mode: 'demo',
      async getGames() {
        return games
          .slice()
          .sort(function (a, b) {
            return b.gameId - a.gameId;
          })
          .map(cloneGame);
      },
      async createGame() {
        var game = {
          gameId: nextId,
          score: 0,
          status: 'Playing',
        };
        nextId += 1;
        games.push(game);
        return cloneGame(game);
      },
      async drawNumber(gameId) {
        var game = findGameOrThrow(gameId);
        if (game.status !== 'Playing') {
          throw new Error('Bu oyun zaten sona erdi.');
        }
        var drawn = Math.floor(randomFn() * 10) + 1;
        if (drawn < 1) {
          drawn = 1;
        } else if (drawn > 10) {
          drawn = 10;
        }
        game.score += drawn;
        if (game.score === TARGET_SCORE) {
          game.status = 'Won';
        } else if (game.score > TARGET_SCORE) {
          game.status = 'Lost';
        }
        return cloneGame(game);
      },
      async stopGame(gameId) {
        var game = findGameOrThrow(gameId);
        if (game.status !== 'Playing') {
          throw new Error('Bu oyun zaten sona erdi.');
        }
        game.status = 'Stopped';
        return cloneGame(game);
      },
    };
  }

  function createApiClient(isDemo, options) {
    if (isDemo) {
      return createDemoApiClient(options);
    }
    return createRealApiClient(options && options.fetchImpl);
  }

  function computeSubtext(game, lastDrawDelta) {
    if (!game) {
      return 'Başlamak için yeni oyun aç.';
    }
    if (game.status === 'Won') {
      if (lastDrawDelta !== null) {
        return 'Son çekilen +' + lastDrawDelta + ' · Tam 21 yaptın.';
      }
      return 'Tam 21 yaptın.';
    }
    if (game.status === 'Lost') {
      var excess = game.score - TARGET_SCORE;
      var excessText = '21’i ' + excess + ' puan aştın.';
      if (lastDrawDelta !== null) {
        return 'Son çekilen +' + lastDrawDelta + ' · ' + excessText;
      }
      return excessText;
    }
    if (game.status === 'Stopped') {
      return game.score + ' puanda durdun.';
    }
    var remaining = Math.max(0, TARGET_SCORE - game.score);
    if (lastDrawDelta !== null) {
      return 'Son çekilen +' + lastDrawDelta + ' · 21’e ' + remaining + ' kaldı.';
    }
    if (game.score === 0) {
      return 'İlk sayını çekerek oyuna başla.';
    }
    return '21’e ' + remaining + ' kaldı.';
  }

  function createController(apiClient, onStateChange) {
    var state = {
      mode: apiClient.mode,
      currentGame: null,
      lastDrawDelta: null,
      history: [],
      isActionBusy: false,
      isHistoryBusy: false,
      gameError: '',
      historyError: '',
    };

    function emit(scoreChanged) {
      if (typeof onStateChange === 'function') {
        onStateChange(
          {
            mode: state.mode,
            currentGame: state.currentGame ? Object.assign({}, state.currentGame) : null,
            lastDrawDelta: state.lastDrawDelta,
            history: state.history.slice(),
            isActionBusy: state.isActionBusy,
            isHistoryBusy: state.isHistoryBusy,
            gameError: state.gameError,
            historyError: state.historyError,
          },
          Boolean(scoreChanged)
        );
      }
    }

    async function refreshHistory(options) {
      var opts = options || {};
      if (state.isHistoryBusy && !opts.force) {
        return false;
      }

      state.isHistoryBusy = true;
      state.historyError = '';
      emit(false);

      try {
        var list = await apiClient.getGames();
        state.history = list;
        state.historyError = '';
        return true;
      } catch (err) {
        var message =
          err && err.message ? err.message : 'Oyun geçmişi yenilenemedi.';
        state.historyError = opts.afterAction
          ? 'Oyun güncellendi ancak geçmiş yenilenemedi: ' + message
          : message;
        return false;
      } finally {
        state.isHistoryBusy = false;
        emit(false);
      }
    }

    async function runGameAction(actionFn, computeDelta) {
      if (state.isActionBusy) {
        return false;
      }

      var previousGame = state.currentGame;
      state.isActionBusy = true;
      state.gameError = '';
      emit(false);

      var updatedGame;
      try {
        updatedGame = await actionFn();
      } catch (err) {
        state.gameError =
          err && err.message ? err.message : 'İşlem tamamlanamadı.';
        state.isActionBusy = false;
        emit(false);
        return false;
      }

      var delta = null;
      if (
        computeDelta &&
        previousGame &&
        previousGame.gameId === updatedGame.gameId
      ) {
        var rawDelta = updatedGame.score - previousGame.score;
        if (rawDelta >= 1 && rawDelta <= 10) {
          delta = rawDelta;
        }
      }

      var scoreChanged =
        !previousGame ||
        previousGame.gameId !== updatedGame.gameId ||
        previousGame.score !== updatedGame.score;

      state.currentGame = updatedGame;
      state.lastDrawDelta = delta;
      state.gameError = '';
      emit(scoreChanged);

      try {
        await refreshHistory({ afterAction: true, force: true });
      } finally {
        state.isActionBusy = false;
        emit(false);
      }

      return true;
    }

    return {
      getState: function () {
        return {
          mode: state.mode,
          currentGame: state.currentGame ? Object.assign({}, state.currentGame) : null,
          lastDrawDelta: state.lastDrawDelta,
          history: state.history.slice(),
          isActionBusy: state.isActionBusy,
          isHistoryBusy: state.isHistoryBusy,
          gameError: state.gameError,
          historyError: state.historyError,
        };
      },
      init: function () {
        emit(false);
        return refreshHistory();
      },
      startNewGame: function () {
        return runGameAction(function () {
          return apiClient.createGame();
        }, false);
      },
      draw: function () {
        if (!isGamePlaying(state.currentGame)) {
          return Promise.resolve(false);
        }
        var targetId = state.currentGame.gameId;
        return runGameAction(function () {
          return apiClient.drawNumber(targetId);
        }, true);
      },
      stop: function () {
        if (!isGamePlaying(state.currentGame)) {
          return Promise.resolve(false);
        }
        var targetId = state.currentGame.gameId;
        return runGameAction(function () {
          return apiClient.stopGame(targetId);
        }, false);
      },
      refreshHistory: function () {
        return refreshHistory();
      },
    };
  }

  function mountApp() {
    var dom = {
      body: document.body,
      demoBadge: document.getElementById('demo-badge'),
      gamePanel: document.getElementById('game-panel'),
      activeGameLabel: document.getElementById('active-game-label'),
      scoreStage: document.getElementById('score-stage'),
      scoreValue: document.getElementById('score-value'),
      scoreSubtext: document.getElementById('score-subtext'),
      targetBar: document.getElementById('target-bar'),
      targetFill: document.getElementById('target-fill'),
      statusDisplay: document.getElementById('status-display'),
      statusText: document.getElementById('status-text'),
      gameError: document.getElementById('game-error'),
      btnNewGame: document.getElementById('btn-new-game'),
      btnDraw: document.getElementById('btn-draw'),
      btnStop: document.getElementById('btn-stop'),
      historyPanel: document.getElementById('history-panel'),
      historyCount: document.getElementById('history-count'),
      btnRefresh: document.getElementById('btn-refresh'),
      historyError: document.getElementById('history-error'),
      historyEmpty: document.getElementById('history-empty'),
      historyTableWrap: document.getElementById('history-table-wrap'),
      historyBody: document.getElementById('history-body'),
    };

    var isDemo = isDemoModeFromSearch(window.location.search);
    var apiClient = createApiClient(isDemo);

    dom.body.dataset.mode = isDemo ? 'demo' : 'real';
    dom.demoBadge.hidden = !isDemo;

    function triggerScorePop() {
      dom.scoreValue.classList.remove('is-updated');
      void dom.scoreValue.offsetWidth;
      dom.scoreValue.classList.add('is-updated');
    }

    function renderHistory(history, currentGame) {
      dom.historyBody.textContent = '';

      if (!history.length) {
        dom.historyEmpty.hidden = false;
        dom.historyTableWrap.hidden = true;
        dom.historyCount.hidden = true;
        return;
      }

      dom.historyEmpty.hidden = true;
      dom.historyTableWrap.hidden = false;
      dom.historyCount.hidden = false;
      dom.historyCount.textContent = history.length + ' oyun';

      var fragment = document.createDocumentFragment();
      for (var i = 0; i < history.length; i += 1) {
        var game = history[i];
        var tr = document.createElement('tr');
        if (currentGame && currentGame.gameId === game.gameId) {
          tr.className = 'is-current-game';
        }

        var tdId = document.createElement('td');
        tdId.className = 'cell-game-id';
        tdId.textContent = '#' + game.gameId;

        var tdScore = document.createElement('td');
        tdScore.className = 'cell-score';
        tdScore.textContent = String(game.score);

        var tdStatus = document.createElement('td');
        tdStatus.className = 'cell-status';

        var statusWrap = document.createElement('span');
        statusWrap.className = 'history-status';
        statusWrap.dataset.status = game.status;

        var mark = document.createElement('span');
        mark.className = 'history-status-mark';
        mark.setAttribute('aria-hidden', 'true');

        var label = document.createElement('span');
        label.textContent = getStatusLabel(game.status);

        statusWrap.appendChild(mark);
        statusWrap.appendChild(label);
        tdStatus.appendChild(statusWrap);

        tr.appendChild(tdId);
        tr.appendChild(tdScore);
        tr.appendChild(tdStatus);
        fragment.appendChild(tr);
      }

      dom.historyBody.appendChild(fragment);
    }

    function render(state, scoreChanged) {
      var game = state.currentGame;
      var statusKey = game ? game.status : 'idle';
      var playing = isGamePlaying(game);
      var score = game ? game.score : 0;

      dom.body.dataset.gameStatus = statusKey;
      dom.gamePanel.setAttribute('aria-busy', state.isActionBusy ? 'true' : 'false');
      dom.historyPanel.setAttribute('aria-busy', state.isHistoryBusy ? 'true' : 'false');

      dom.activeGameLabel.textContent = game ? 'Oyun #' + game.gameId : 'Oyun seçilmedi';
      dom.scoreStage.dataset.status = statusKey;
      dom.scoreValue.textContent = String(score);
      if (scoreChanged) {
        triggerScorePop();
      }
      dom.scoreSubtext.textContent = computeSubtext(game, state.lastDrawDelta);

      var ratio = Math.max(0, Math.min(1, score / TARGET_SCORE));
      dom.targetFill.style.transform = 'scaleX(' + ratio.toFixed(4) + ')';
      dom.targetBar.setAttribute('aria-valuenow', String(Math.min(score, TARGET_SCORE)));
      dom.targetBar.setAttribute('aria-valuetext', score + ' / ' + TARGET_SCORE);

      dom.statusDisplay.dataset.status = statusKey;
      dom.statusText.textContent = game ? getStatusLabel(game.status) : 'Oyun bekleniyor';

      // Primary visual focus shifts to "Sayı çek" while playing, and "Yeni oyun" when idle or finished
      dom.btnNewGame.className = playing ? 'btn btn-secondary' : 'btn btn-primary';
      dom.btnDraw.className = playing ? 'btn btn-primary' : 'btn btn-secondary';

      dom.btnNewGame.disabled = state.isActionBusy;
      dom.btnDraw.disabled = state.isActionBusy || !playing;
      dom.btnStop.disabled = state.isActionBusy || !playing;

      dom.btnRefresh.disabled = state.isHistoryBusy;
      dom.btnRefresh.textContent = state.isHistoryBusy ? 'Yenileniyor…' : 'Yenile';

      if (state.gameError) {
        dom.gameError.textContent = state.gameError;
        dom.gameError.hidden = false;
      } else {
        dom.gameError.textContent = '';
        dom.gameError.hidden = true;
      }

      if (state.historyError) {
        dom.historyError.textContent = state.historyError;
        dom.historyError.hidden = false;
      } else {
        dom.historyError.textContent = '';
        dom.historyError.hidden = true;
      }

      renderHistory(state.history, game);
    }

    var controller = createController(apiClient, render);

    dom.btnNewGame.addEventListener('click', function () {
      controller.startNewGame();
    });

    dom.btnDraw.addEventListener('click', function () {
      controller.draw();
    });

    dom.btnStop.addEventListener('click', function () {
      controller.stop();
    });

    dom.btnRefresh.addEventListener('click', function () {
      controller.refreshHistory();
    });

    controller.init();
  }

  global.Mini21 = {
    TARGET_SCORE: TARGET_SCORE,
    STATUS_LABELS: STATUS_LABELS,
    getStatusLabel: getStatusLabel,
    isGamePlaying: isGamePlaying,
    isDemoModeFromSearch: isDemoModeFromSearch,
    normalizeGame: normalizeGame,
    normalizeGameList: normalizeGameList,
    extractHttpErrorMessage: extractHttpErrorMessage,
    createRealApiClient: createRealApiClient,
    createDemoApiClient: createDemoApiClient,
    createApiClient: createApiClient,
    computeSubtext: computeSubtext,
    createController: createController,
  };

  if (typeof document !== 'undefined') {
    if (document.readyState === 'loading') {
      document.addEventListener('DOMContentLoaded', mountApp);
    } else {
      mountApp();
    }
  }
})(typeof window !== 'undefined' ? window : globalThis);
