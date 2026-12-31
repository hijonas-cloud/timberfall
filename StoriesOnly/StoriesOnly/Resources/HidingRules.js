// ============================================================================
//  HidingRules.js  -  EVERYTHING StoriesOnly hides or blocks is listed here.
//
//  When Instagram changes its website and something shows up again, this is the
//  only file you should need to edit. The README explains how, step by step.
//
//  The file has four parts:
//    1. words      Button texts in many languages. Only used as a backup.
//    2. safePages  Pages where nothing is ever hidden (login, security checks).
//    3. routes     Page addresses that are blocked.
//    4. rules      Things on a page that are hidden.
//
//  Each route and rule has a "setting". That is the switch in the app that
//  turns it on:
//    reelsTab, feedReels, homeFeed, explore, suggested, sponsored,
//    likeCounts, comments, notifications, messages, appBanners
//
//  A rule can hide things in two ways, and may use both:
//    css:  a list of CSS selectors. Fast, hides before you ever see it.
//    find: a function returning a list of elements, for things CSS can't
//          describe. "h" holds small helpers (see Engine.js, "HELPERS").
//
//  Tips for good selectors:
//    Good:  a[href="/reels/"]   links, roles and aria-labels rarely change
//    Bad:   div.x1i10hfl        random class names change every week
//
//  A mistake inside one rule only switches off that rule. The page, and all the
//  other rules, keep working. The Debug screen in the app shows the error.
// ============================================================================

globalThis.StoriesOnlyRules = {

  // --------------------------------------------------------------------------
  // 1. WORDS
  // Compared with the WHOLE text of a button or label, ignoring upper/lower
  // case. Is your language missing or wrong? Add the exact text you see.
  // --------------------------------------------------------------------------
  words: {
    sponsored: [
      "Sponsored", "Ad", "Sponsoreret", "Sponset", "Sponsrat", "Sponsrad", "Annonse", "Annonce",
      "Gesponsert", "Anzeige", "Gesponsord", "Sponsorisé", "Publicité", "Publicidad", "Patrocinado",
      "Sponsorizzato", "Sponsorowane", "Sponsorlu", "Sponsoroitu", "Реклама", "ממומן", "מודעה",
      "مُموَّل", "ممول", "إعلان", "広告", "광고", "赞助内容", "贊助", "प्रायोजित", "Bersponsor"
    ],
    suggested: [
      "Suggested for you", "Suggested posts", "Suggested reels", "Suggestions for you", "Suggested accounts",
      "Foreslået til dig", "Forslag til dig", "Foreslåede opslag", "Foreslått for deg", "Forslag til deg",
      "Föreslaget för dig", "Förslag för dig", "Förslag till dig", "Vorschläge für dich", "Für dich vorgeschlagen",
      "Voorgesteld voor jou", "Suggesties voor jou", "Suggestions pour vous", "Suggestion pour vous",
      "Sugerencias para ti", "Sugerencia para ti", "Sugestões para você", "Sugestões para ti", "Sugerido para você",
      "Suggerimenti per te", "Suggeriti per te", "Propozycje dla Ciebie", "Senin için önerilenler",
      "Ehdotuksia sinulle", "Рекомендации для вас", "Рекомендації для вас", "הצעות בשבילך", "הצעות עבורך",
      "مقترح لك", "اقتراحات لك", "あなたへのおすすめ", "おすすめ", "회원님을 위한 추천", "为你推荐", "為你推薦",
      "Disarankan untuk Anda"
    ],
    follow: [
      "Follow", "Følg", "Følg tilbage", "Följ", "Folgen", "Volgen", "Suivre", "Seguir", "Segui", "Obserwuj",
      "Takip Et", "Seuraa", "Подписаться", "Стежити", "עקוב", "לעקוב", "מעקב", "متابعة", "フォロー", "フォローする",
      "팔로우", "关注", "關注", "追蹤", "Ikuti"
    ],
    // aria-label of the heart icon under a post.
    like: [
      "Like", "Unlike", "Synes godt om", "Synes ikke godt om", "Liker", "Lik", "Gilla", "Sluta gilla", "Gefällt mir",
      "Gefällt mir nicht mehr", "Vind ik leuk", "J’aime", "J'aime", "Je n’aime plus", "Me gusta", "Ya no me gusta",
      "Curtir", "Descurtir", "Gosto", "Mi piace", "Non mi piace più", "Lubię to!", "Beğen", "Vazgeç", "Tykkää",
      "Нравится", "Не нравится", "אהבתי", "לייק", "أعجبني", "いいね！", "좋아요", "赞", "讚", "Suka"
    ],
    // aria-label of the speech bubble icon under a post.
    comment: [
      "Comment", "Kommentér", "Kommenter", "Kommentar", "Kommentera", "Kommentieren", "Opmerking plaatsen", "Reageren",
      "Commenter", "Comentar", "Commenta", "Dodaj komentarz", "Komentarz", "Yorum Yap", "Yorum", "Kommentoi",
      "Комментировать", "Коментувати", "תגובה", "להגיב", "تعليق", "コメントする", "댓글 달기", "评论", "留言", "Komentari"
    ],
    // The word after the number in "1,234 likes".
    likesAfterNumber: [
      "like", "likes", "others", "synes godt om", "liker", "likerklikk", "gilla-markeringar", "„gefällt mir“-angaben",
      "vind-ik-leuks", "j’aime", "j'aime", "me gusta", "curtidas", "curtida", "gostos", "mi piace", "polubień", "beğenme",
      "tykkäystä", "отметок \"нравится\"", "לייקים", "suka"
    ],
    notifications: [
      "Notifications", "Notifikationer", "Meddelelser", "Varsler", "Aviseringar", "Notiser", "Benachrichtigungen",
      "Meldingen", "Notificaciones", "Notificações", "Notifiche", "Powiadomienia", "Bildirimler", "Ilmoitukset",
      "Уведомления", "Сповіщення", "התראות", "الإشعارات", "お知らせ", "알림", "通知", "Notifikasi"
    ],
    openApp: [
      "Open app", "Open in app", "Open the app", "Use app", "Use the app", "Get app", "Get the app", "Open Instagram",
      "Switch to the app", "Install app", "Åbn app", "Åbn appen", "Åbn i app", "Brug appen", "Hent appen",
      "Åpne appen", "Bruk appen", "Öppna appen", "Använd appen", "App öffnen", "In App öffnen", "App verwenden",
      "App holen", "App openen", "App gebruiken", "Ouvrir l’application", "Ouvrir l’app", "Utiliser l’application",
      "Abrir app", "Abrir la app", "Abrir aplicación", "Usar la app", "Abrir aplicativo", "Usar o app", "Apri app",
      "Apri l'app", "Usa l'app", "Otwórz aplikację", "Uygulamayı aç", "Avaa sovellus", "Открыть приложение",
      "Відкрити додаток", "פתיחת האפליקציה", "פתח את האפליקציה", "فتح التطبيق", "アプリを開く", "앱 열기", "앱에서 열기",
      "打开应用", "打開應用程式", "Buka aplikasi"
    ]
  },

  // --------------------------------------------------------------------------
  // 2. SAFE PAGES
  // Nothing is hidden or blocked here, so login and security checks can't break.
  // --------------------------------------------------------------------------
  safePages: [
    /^\/accounts\/(?!activity)/,     // login, sign up, password reset, account settings
    /^\/challenge\//,                // "Was this you?" security checks
    /^\/auth_platform\//,            // codes sent by e-mail or SMS
    /^\/two_factor/,
    /^\/(consent|privacy|legal|oauth|fxcal|checkpoint|suspended)(\/|$)/
  ],
  // The same goes for any page showing one of these: a password box, a link to
  // log in or sign up, or Instagram's start page. Instagram's start page uses the address "/" for both
  // the login screen and your home feed, so the address alone isn't enough.
  loginSigns: 'input[type="password"], a[href*="/accounts/login"], a[href*="/accounts/emailsignup"], ' +
              'a[href*="/accounts/signup"], form[action*="/accounts/login"], ' +
              // The start page: a profile link without a name, and one big box.
              'body:has(a[href^="/u/profile"]) main > article',

  // --------------------------------------------------------------------------
  // 3. ROUTES - blocked addresses
  // "path" is tested against the part after instagram.com. "/" can never be
  // blocked. You are sent home, unless "to" names somewhere else.
  //
  // Note: /explore/ itself is NOT blocked, because Instagram's search box lives
  // on that page. Its suggestions are hidden by the "explore-grid" rule below.
  // --------------------------------------------------------------------------
  routes: [
    // The Reels tab, a single reel, and reels by one sound (/reels/audio/...).
    { id: "url-reels", setting: "reelsTab", path: /^\/reels?(\/|$)/ },
    // Reels opened from a profile: /someone/reels/ and /someone/reel/ABC/
    { id: "url-profile-reels", setting: "reelsTab",
      path: /^\/(?!(?:stories|direct|explore|p|accounts)\/)[^\/]+\/reels?(\/|$)/ },
    // Lists of suggested accounts.
    { id: "url-suggested-people", setting: "suggested", path: /^\/explore\/people(\/|$)/ },
    { id: "url-notifications", setting: "notifications", path: /^\/(notifications|accounts\/activity)(\/|$)/ },
    { id: "url-messages", setting: "messages", path: /^\/(u\/)?direct(\/|$)/ },
    // The comments page of a post: go back to the post itself.
    { id: "url-comments", setting: "comments", path: /^\/(?:[^\/]+\/)?p\/[^\/]+\/comments(\/|$)/,
      to: function (path) { return path.replace(/comments.*$/, ""); } }
  ],

  // --------------------------------------------------------------------------
  // 4. RULES - hidden parts of a page
  // "pages" limits a rule to some addresses. Leave it out for every page.
  // --------------------------------------------------------------------------
  rules: [

    // ---- Reels tab and Reels pages -----------------------------------------
    {
      id: "reels-tab", setting: "reelsTab",
      // The first is the main tab, the second the Reels tab on a profile.
      css: ['a[href="/reels/"]', 'a[href$="/reels/"][role="tab"]'],
      find: function (h) { return h.all('a[href="/reels/"]').map(h.wholeButton); }
    },
    {
      id: "reels-in-grids", setting: "reelsTab",
      // Reel thumbnails on Explore and profiles. Never in messages.
      pages: [/^\/explore\//, /^\/(?!(?:direct|stories|p|reels?|u)\/)[^\/]+\/(?:tagged\/)?$/],
      css: ['main a[href*="/reel/"]']
    },

    // ---- Reels inside the home feed ----------------------------------------
    {
      id: "reels-in-feed", setting: "feedReels", pages: [/^\/$/],
      css: [
        'main article:has(a[href*="/reel/"])',
        'main article:has(a[href^="/reels/"])'
      ],
      // Rows of suggested reels between the posts.
      find: function (h) {
        return h.all('main a[href*="/reel/"], main a[href^="/reels/"]')
          .filter(function (a) { return !a.closest("article"); })
          .map(function (a) { return h.boxWithout(a, h.KEEP); });
      }
    },

    // ---- Entire home feed, keeping the stories bar --------------------------
    {
      id: "home-feed-posts", setting: "homeFeed", pages: [/^\/$/],
      // Only boxes that look like a post. The login screen is an <article> too!
      css: ['main article:has(header, time, a[href*="/p/"], a[href*="/reel/"])']
    },
    {
      // Hides everything below the stories bar, including the invisible marker
      // that would otherwise keep loading more posts and use up your data.
      id: "home-feed-below-stories", setting: "homeFeed", pages: [/^\/$/],
      sticky: true,   // stay hidden, even if Instagram empties the box
      find: function (h) {
        var tray = h.storyTray();
        var post = h.first("main article");
        if (!tray || !post) return [];
        var box = tray;
        while (box.parentElement && !box.parentElement.contains(post)) box = box.parentElement;
        return h.siblingsAfter(box).filter(function (el) { return !h.has(el, h.NAVIGATION); });
      }
    },

    // ---- Explore suggestions, keeping search usable -------------------------
    {
      id: "explore-grid", setting: "explore", pages: [/^\/explore\/$/],
      css: ['main a[href*="/p/"]', 'main a[href*="/reel/"]', 'main a[href^="/reels/"]'],
      find: function (h) {
        var tile = h.first('main a[href*="/p/"], main a[href*="/reel/"], main a[href^="/reels/"]');
        if (!tile) return [];
        // Stop growing at the search box, or at links that could be search results.
        var keep = 'input, form, nav, [role="search"], ' +
                   'a[href]:not([href*="/p/"]):not([href*="/reel/"]):not([href^="/reels/"])';
        var box = h.boxWithout(tile, keep);
        var tail = h.siblingsAfter(box).filter(function (el) { return !h.has(el, "input, a, button, [role=button]"); });
        return [box].concat(tail);
      }
    },

    // ---- Suggested posts and accounts ---------------------------------------
    {
      id: "suggested-posts", setting: "suggested", pages: [/^\/$/],
      // Posts by people you follow have no Follow button, suggested ones do.
      find: function (h) {
        return h.all("main article").filter(function (post) {
          return h.headerTexts(post).some(function (t) {
            return h.isWord(t.text, "suggested") ||
                   (h.isWord(t.text, "follow") && t.el.closest('button, [role="button"]'));
          });
        });
      }
    },
    {
      id: "suggested-accounts", setting: "suggested",
      pages: [/^\/$/, /^\/(?!(?:direct|stories|p|reels?|explore)\/)[^\/]+\/$/],
      // The "See all" link works in every language. The title is the backup.
      find: function (h) {
        var links = h.all('main a[href^="/explore/people"]');
        var titles = h.texts(h.first("main")).filter(function (t) {
          return h.isWord(t.text, "suggested") && !t.el.closest("article");
        }).map(function (t) { return t.el; });
        return links.concat(titles).map(function (el) { return h.boxWithout(el, h.KEEP); });
      }
    },

    // ---- Sponsored posts ----------------------------------------------------
    {
      id: "sponsored-links", setting: "sponsored", pages: [/^\/$/],
      css: [
        'main article:has(a[href*="/ads/about"])',
        'main article:has(a[href*="/ads/ig_redirect"])',
        'main article:has(a[href*="facebook.com/ads/"])'
      ]
    },
    {
      id: "sponsored-label", setting: "sponsored", pages: [/^\/$/],
      find: function (h) {
        return h.all("main article").filter(function (post) {
          return h.headerTexts(post).some(function (t) { return h.isWord(t.text, "sponsored"); });
        });
      }
    },

    // ---- Like counts --------------------------------------------------------
    {
      id: "likes-link", setting: "likeCounts",
      css: ['a[href*="/liked_by/"]']
    },
    {
      id: "likes-number", setting: "likeCounts",
      pages: [/^\/$/, /^\/(?:[^\/]+\/)?(?:p|reels?)\//],
      find: function (h) {
        // The number beside the heart, and texts like "1,234 likes".
        return h.numbersBeside("like", 0).concat(
          h.texts(h.first("main")).filter(function (t) { return h.isCountOf(t.text, "likesAfterNumber"); })
            .map(function (t) { return t.el; }));
      }
    },

    // ---- Comments -----------------------------------------------------------
    {
      id: "comments-links", setting: "comments",
      pages: [/^\/$/, /^\/(?:[^\/]+\/)?(?:p|reels?)\//],
      // "View all comments" and the box for writing one. Because of "pages",
      // this never touches message or story replies.
      css: ['main a[href*="/comments/"]', "main form:has(textarea)"]
    },
    {
      id: "comments-button", setting: "comments",
      pages: [/^\/$/, /^\/(?:[^\/]+\/)?(?:p|reels?)\//],
      find: function (h) { return h.actionButtons("comment", 1).concat(h.numbersBeside("comment", 1)); }
    },
    {
      id: "comments-list", setting: "comments", pages: [/^\/(?:[^\/]+\/)?(?:p|reels?)\//],
      // Every comment has its own link with /c/ in it. The caption does not.
      find: function (h) {
        return h.all('main a[href*="/c/"]').map(function (link) {
          return h.boxWithout(link, "h1, header, section, form, video, article", function (parent) {
            // Stop before the box also holds the caption's own time label.
            return h.all("time", parent).some(function (t) { return !t.closest('a[href*="/c/"]'); });
          });
        });
      }
    },

    // ---- Notifications button ----------------------------------------------
    {
      id: "notifications-button", setting: "notifications",
      css: ['a[href^="/notifications"]', 'a[href^="/accounts/activity"]'],
      find: function (h) {
        return h.all('a[href^="/notifications"], a[href^="/accounts/activity"]')
          .concat(h.iconButtons("notifications")).map(h.wholeButton);
      }
    },

    // ---- Messages button ----------------------------------------------------
    {
      id: "messages-button", setting: "messages",
      css: ['a[href^="/direct/"]', 'a[href^="/u/direct/"]'],
      find: function (h) { return h.all('a[href^="/direct/"], a[href^="/u/direct/"]').map(h.wholeButton); }
    },

    // ---- "Open in app" and "Get the app" banners ----------------------------
    {
      id: "app-links", setting: "appBanners",
      css: [
        'a[href^="instagram:"]', 'a[href*="apps.apple.com"]', 'a[href*="itunes.apple.com"]',
        'a[href*="play.google.com/store"]'
      ]
    },
    {
      id: "app-banners", setting: "appBanners",
      find: function (h) {
        return h.all('a, button, [role="button"]').filter(function (el) {
          return h.isWord(el.textContent, "openApp") || /^(instagram:|https?:\/\/(apps|itunes)\.apple\.com)/.test(el.getAttribute("href") || "");
        }).map(function (el) {
          var dialog = el.closest('[role="dialog"]');
          if (dialog && !h.has(dialog, "input, textarea, article, video")) return h.popup(dialog);
          return h.boxWithout(el, h.KEEP + ', main, video, canvas, a[href^="/"]', function (parent) {
            // Never take another button along: on Instagram's start page, "Log in"
            // is in the same box as "Open Instagram". A bare X to close is fine.
            return h.all('a, button, [role="button"]', parent).some(function (other) {
              return other.textContent.trim() && !h.isWord(other.textContent, "openApp") && !other.contains(el);
            });
          });
        });
      }
    }
  ]
};
