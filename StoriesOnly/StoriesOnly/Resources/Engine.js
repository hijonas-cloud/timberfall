// ============================================================================
//  Engine.js  -  the machinery that applies HidingRules.js.
//  You normally do NOT need to edit this file.
//
//  It runs in its own "content world": it can see the page, but Instagram's
//  scripts can't see it. It never reads cookies, passwords or typed text. The
//  only things it tells the app are rule names, counts, and a reel's id.
// ============================================================================

(function () {
  "use strict";
  var RULES = globalThis.StoriesOnlyRules || { words: {}, safePages: [], routes: [], rules: [], missing: true };

  // ==== ADDRESSES (also used by the native side, which has no "document") ====

  function pathOf(url) {
    var m = /^https?:\/\/(?:[^\/?#]*\.)?instagram\.com(?::\d+)?(\/[^?#]*)?(?:[?#]|$)/i.exec(String(url || ""));
    if (!m) return null;                       // not an Instagram page
    var path = (m[1] || "/").replace(/\/{2,}/g, "/");
    return path.charAt(path.length - 1) === "/" ? path : path + "/";
  }

  function matches(list, path) {
    return list.some(function (re) { return re.test(path); });
  }

  function reelId(path) {
    var m = /^\/(?:(?!(?:stories|direct|explore|p|accounts|reels?)\/)[^\/]+\/)?reels?\/([^\/]+)\/$/.exec(path);
    return m && m[1] !== "audio" ? m[1] : null;
  }

  // Decides whether going from one address to another is allowed.
  //   allowedReel: id of the reel that was opened from a message, or null.
  function decide(from, to, config, allowedReel) {
    var path = pathOf(to);
    var result = { block: false, rule: null, to: "/", allowedReel: allowedReel || null, singleReel: false };
    if (path === null || matches(RULES.safePages, path)) return result;

    var settings = config.settings || {};
    var id = reelId(path);
    var fromMessages = /^\/(u\/)?direct\//.test(pathOf(from) || "");
    if (settings.reelsTab && config.allowMessageReel && id && (fromMessages || id === allowedReel)) {
      result.allowedReel = id;
      result.singleReel = true;
      return result;
    }

    for (var i = 0; i < RULES.routes.length && path !== "/" && !config.paused; i++) {
      var route = RULES.routes[i];
      try {
        if (!settings[route.setting] || !route.path.test(path)) continue;
        result.block = true;
        result.rule = route.id;
        if (route.to) result.to = route.to(path);
        // Scrolled on from a reel opened in a message: back to the messages.
        else if (id && allowedReel && !settings.messages) result.to = "/direct/inbox/";
        return result;
      } catch (e) { /* a broken route must not stop the others */ }
    }
    // The permission for a reel ends once you leave it and the messages.
    if (!/^\/(u\/)?direct\//.test(path)) result.allowedReel = null;
    return result;
  }

  var api = globalThis.StoriesOnlyEngine = { decide: decide, routeCount: RULES.routes.length };
  if (typeof document === "undefined") return;             // native side stops here
  if (pathOf(location.href) === null) return;              // e.g. Facebook login

  // ==== HELPERS (the "h" that rules receive) =================================

  function normalise(text) {
    return String(text || "").replace(/[\s\u200e\u200f]+/g, " ").trim().toLowerCase();
  }
  var words = {};
  Object.keys(RULES.words).forEach(function (key) {
    words[key] = new Set(RULES.words[key].map(normalise));
  });

  // "1,234", "12.3k", "4 mil", "1.2万". A unit must be a whole word, so that the
  // "m" in "3 me gusta" is not read as "million".
  var NUMBER = "\\d[\\d.,\\s]*(?:[万萬만천]|(?:k|m|mn|b|t|tys\\.?|mil|mio\\.?|mln|tn|tuh\\.?|тыс\\.?|млн|rb|jt)(?=\\s|$))?";
  var ONLY_NUMBER = new RegExp("^" + NUMBER + "$", "i");
  var NUMBER_THEN_WORD = new RegExp("^" + NUMBER + "\\s*(.+)$", "i");

  var h = {
    // Parts that must never disappear together with something else.
    NAVIGATION: 'nav, a[href="/"], a[href^="/?"], a[href^="/u/"], a[href="/explore/"], a[href="/direct/inbox/"]',
    KEEP: 'nav, header, article, input, textarea, form, [role="tablist"], [data-pagelet="story_tray"], ' +
          '[role="menu"], a[href^="/stories/"], a[href="/"], a[href^="/?"], a[href^="/u/"], a[href="/explore/"], a[href="/direct/inbox/"]',

    all: function (selector, root) { return Array.from((root || document).querySelectorAll(selector)); },
    first: function (selector, root) { return (root || document).querySelector(selector); },
    has: function (el, selector) { return el.matches(selector) || !!el.querySelector(selector); },
    isWord: function (text, list) { return words[list].has(normalise(text)); },
    isCountOf: function (text, list) {
      var m = NUMBER_THEN_WORD.exec(normalise(text));
      return !!m && words[list].has(m[1]);
    },

    // Every piece of visible text: [{ el, text }].
    texts: function (root, limit) {
      var found = [];
      if (!root) return found;
      var walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT), node;
      while ((node = walker.nextNode()) && found.length < (limit || 4000)) {
        var el = node.parentElement;
        if (!el || !node.data.trim() || /^(SCRIPT|STYLE|TEXTAREA)$/.test(el.tagName)) continue;
        found.push({ el: el, text: node.data });
      }
      return found;
    },
    // The top of a post only (name, label, Follow), so captions can't match.
    headerTexts: function (post) { return h.texts(post, 10); },

    // Grows from an element to the largest box around it that does not contain
    // `keep` (or for which stop(box) is true). Never as large as the page.
    boxWithout: function (el, keep, stop) {
      var box = el;
      for (var p = box.parentElement; p; p = box.parentElement) {
        if (/^(MAIN|BODY|HTML)$/.test(p.tagName) || p.getAttribute("role") === "main") break;
        if (p.querySelector("main") || p.matches(keep) || p.querySelector(keep) || (stop && stop(p))) break;
        box = p;
      }
      return box;
    },
    // A link plus the empty wrapper around it, so no gap is left in a menu bar.
    wholeButton: function (el) {
      return h.boxWithout(el, "nav, header, main", function (p) {
        return p.querySelectorAll('a, button, [role="button"], input').length > 1 ||
               normalise(p.textContent) !== normalise(el.textContent);
      });
    },
    popup: function (dialog) {
      var box = dialog;
      for (var p = box.parentElement; p && p !== document.body && !h.has(p, "main, nav, article"); p = p.parentElement) box = p;
      return box;
    },
    siblingsAfter: function (el) {
      var list = [];
      for (var s = el.nextElementSibling; s; s = s.nextElementSibling) {
        if (!/^(SCRIPT|STYLE|LINK)$/.test(s.tagName)) list.push(s);
      }
      return list;
    },
    // The stories bar: its own name, its links, or the drawn rings (canvas).
    storyTray: function () {
      return h.all('main [data-pagelet="story_tray"], main a[href^="/stories/"], main [role="menu"], main canvas')
        .filter(function (el) { return !el.closest("article"); })[0] || null;
    },

    iconButtons: function (list) {
      return h.all("svg[aria-label]").filter(function (svg) { return h.isWord(svg.getAttribute("aria-label"), list); })
        .map(function (svg) { return svg.closest('a, button, [role="button"]'); }).filter(Boolean);
    },
    // Icons below posts, by aria-label. If the language is unknown, by position
    // (0 = heart, 1 = comment), which is the same in every language.
    actionIcons: function (list, position) {
      var icons = h.all("main svg[aria-label]").filter(function (svg) {
        return h.isWord(svg.getAttribute("aria-label"), list) && !svg.closest('a[href*="/c/"], ul li');
      });
      h.all("main article section").forEach(function (bar) {
        var inBar = h.all("svg", bar);
        var known = inBar.some(function (svg) {
          var label = svg.getAttribute("aria-label");
          return h.isWord(label, "like") || h.isWord(label, "comment");
        });
        if (!known && inBar.length >= 3) icons.push(inBar[position]);   // like, comment, share...
      });
      return icons;
    },
    actionButtons: function (list, position) {
      return h.actionIcons(list, position).map(function (svg) { return svg.closest('a, button, [role="button"]'); })
        .filter(Boolean);
    },
    // The number that directly follows an icon, before the next icon.
    numbersBeside: function (list, position) {
      return h.actionIcons(list, position).map(function (svg) {
        var bar = svg.closest("section") || svg.closest("article") || h.first("main");
        var walker = document.createTreeWalker(bar, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT), node;
        walker.currentNode = svg;
        while ((node = walker.nextNode())) {
          if (svg.contains(node)) continue;
          if (node.nodeType === 1 && node.tagName.toLowerCase() === "svg") return null;
          if (node.nodeType === 3 && node.data.trim()) return ONLY_NUMBER.test(node.data.trim()) ? node.parentElement : null;
        }
        return null;
      }).filter(Boolean);
    }
  };

  // ==== HIDING ===============================================================

  var MARK = "data-storiesonly-hidden";
  var config = globalThis.StoriesOnlyConfig || { settings: {} };
  var allowedReel = config.allowedReel || null;
  var singleReel = false;
  var lastURL = "";
  var style = null, sheetText = null, adopted = null, adoptedText = "";
  var marked = new Map();          // rule id -> Set of hidden elements
  var stats = {};                  // rule id -> { now, most, error }
  var lastReport = "";

  function post(message) {
    try { webkit.messageHandlers.storiesOnly.postMessage(message); } catch (e) { /* not in the app */ }
  }

  function isSafePage(path) {
    return matches(RULES.safePages, path) || !!document.querySelector(RULES.loginSigns || 'input[type="password"]');
  }

  // Normally a <style> tag. If the page's security policy (CSP) refuses it, an
  // "adopted" style sheet, which such a policy does not cover.
  function setSheet(text) {
    if (!document.documentElement) return;
    if (!style) style = document.createElement("style");
    if (!style.isConnected) {
      (document.head || document.documentElement).appendChild(style);
      sheetText = null;
    }
    if (sheetText !== text) { style.textContent = text; sheetText = text; }
    if (style.sheet && style.sheet.cssRules.length) {
      if (adopted && adoptedText) { adopted.replaceSync(""); adoptedText = ""; }
      return;
    }
    if (!adopted) adopted = new CSSStyleSheet();
    if (adoptedText !== text) { adopted.replaceSync(text); adoptedText = text; }
    if (Array.from(document.adoptedStyleSheets).indexOf(adopted) < 0) {
      document.adoptedStyleSheets = Array.from(document.adoptedStyleSheets).concat(adopted);
    }
  }

  function scan() {
    var path = pathOf(location.href) || "/";
    var safe = isSafePage(path);
    var css = ["[" + MARK + "]{display:none!important}"];
    var wanted = new Set();
    var unlock = false;

    RULES.rules.forEach(function (rule) {
      var stat = stats[rule.id] = stats[rule.id] || { now: 0, most: 0, error: null };
      var active = !safe && !!config.settings[rule.setting] && (!rule.pages || matches(rule.pages, path));
      var hits = new Set();
      stat.now = 0;
      stat.error = null;
      if (!active) { marked.delete(rule.id); return; }

      (rule.css || []).forEach(function (selector) {
        try {
          document.querySelectorAll(selector).forEach(function (el) { hits.add(el); });
          css.push(selector + "{display:none!important}");   // only if it is valid
        } catch (e) { stat.error = "Selector not understood: " + selector; }
      });
      if (rule.find) {
        var found = new Set();
        try {
          rule.find(h).forEach(function (el) {
            // Last line of defence: never hide the page itself.
            if (el && !/^(HTML|BODY|MAIN)$/.test(el.tagName) && !el.querySelector("main")) found.add(el);
          });
        } catch (e) { stat.error = String((e && e.message) || e); }
        if (rule.sticky && marked.has(rule.id)) {
          marked.get(rule.id).forEach(function (el) { if (el.isConnected) found.add(el); });
        }
        marked.set(rule.id, found);
        found.forEach(function (el) {
          wanted.add(el);
          hits.add(el);
          if (h.has(el, '[role="dialog"]')) unlock = true;
        });
      }
      stat.now = hits.size;
      stat.most = Math.max(stat.most, stat.now);
    });

    // A hidden pop-up may have frozen scrolling. Undo that.
    if (unlock) css.push("html,body{overflow:auto!important;position:static!important}");
    setSheet(css.join("\n"));
    document.querySelectorAll("[" + MARK + "]").forEach(function (el) { if (!wanted.has(el)) el.removeAttribute(MARK); });
    wanted.forEach(function (el) { if (!el.hasAttribute(MARK)) el.setAttribute(MARK, ""); });
    report(safe);
  }

  function report(safe) {
    var message = {
      type: "report", safePage: safe, singleReel: singleReel, rulesMissing: !!RULES.missing,
      rules: RULES.rules.map(function (rule) {
        var s = stats[rule.id];
        return { id: rule.id, setting: rule.setting, now: s.now, most: s.most, error: s.error || "" };
      })
    };
    var key = JSON.stringify(message);
    if (key !== lastReport) { lastReport = key; post(message); }
  }

  // Many changes in a row lead to one scan, at most about ten per second.
  var timer = null, lastScan = 0;
  function schedule() {
    if (timer !== null) return;
    timer = setTimeout(function () {
      timer = null;
      lastScan = Date.now();
      checkURL();
      try { scan(); } catch (e) { post({ type: "error", message: String((e && e.message) || e) }); }
    }, Math.max(10, 100 - (Date.now() - lastScan)));
  }

  // ==== PAGE CHANGES WITHOUT A RELOAD ========================================

  // Covers the page while the app takes you away from a blocked address.
  function curtain() {
    var root = document.documentElement;
    root.style.setProperty("visibility", "hidden", "important");
    document.querySelectorAll("video, audio").forEach(function (m) { m.pause(); });
    setTimeout(function () { root.style.removeProperty("visibility"); }, 2500);   // never stay blank
  }

  function checkURL() {
    var url = location.href;
    if (url === lastURL) return;
    var d = decide(lastURL, url, config, allowedReel);
    lastURL = url;
    singleReel = d.singleReel;
    if (d.allowedReel !== allowedReel) {
      allowedReel = d.allowedReel;
      post({ type: "allowReel", id: allowedReel || "" });
    }
    if (d.block) {
      curtain();
      post({ type: "blocked", rule: d.rule, to: d.to, redirect: true });
    }
    schedule();
  }

  // Taps on links to blocked pages do nothing, instead of flashing that page.
  window.addEventListener("click", function (event) {
    var link = event.target && event.target.closest ? event.target.closest("a[href]") : null;
    if (!link) return;
    checkURL();
    var d = decide(location.href, link.href, config, allowedReel);
    if (!d.block) return;
    event.preventDefault();
    event.stopImmediatePropagation();
    post({ type: "blocked", rule: d.rule, to: d.to, redirect: false });
  }, true);

  // A reel from a message plays by itself: swiping up or down is switched off.
  var touch = null;
  function mayScroll(target) {
    return !singleReel || !!(target && target.closest && target.closest('[role="dialog"], textarea, input'));
  }
  window.addEventListener("touchstart", function (e) {
    touch = e.touches.length === 1 ? { x: e.touches[0].clientX, y: e.touches[0].clientY } : null;
  }, { capture: true, passive: true });
  window.addEventListener("touchmove", function (e) {
    if (!touch || !e.cancelable || mayScroll(e.target)) return;
    var dx = Math.abs(e.touches[0].clientX - touch.x), dy = Math.abs(e.touches[0].clientY - touch.y);
    if (dy >= dx) { e.preventDefault(); e.stopImmediatePropagation(); }
  }, { capture: true, passive: false });
  window.addEventListener("wheel", function (e) {
    if (!mayScroll(e.target)) { e.preventDefault(); e.stopImmediatePropagation(); }
  }, { capture: true, passive: false });
  window.addEventListener("keydown", function (e) {
    if (/^(ArrowDown|ArrowUp|PageDown|PageUp)$/.test(e.key) && !mayScroll(e.target)) {
      e.preventDefault(); e.stopImmediatePropagation();
    }
  }, true);

  // ==== START ================================================================

  // Called by the app when a switch changes, and when the address changes.
  api.update = function (newConfig) {
    config = newConfig;
    allowedReel = config.allowedReel || null;
    lastURL = "";            // judge the current page again with the new switches
    checkURL();
    scan();
  };
  api.check = function () { checkURL(); };

  new MutationObserver(schedule).observe(document, {
    childList: true, subtree: true, attributes: true, attributeFilter: ["href", "aria-label"]
  });
  window.addEventListener("popstate", checkURL);
  document.addEventListener("DOMContentLoaded", schedule);
  setInterval(checkURL, 1000);
  checkURL();
  try { scan(); } catch (e) { post({ type: "error", message: String((e && e.message) || e) }); }
})();
