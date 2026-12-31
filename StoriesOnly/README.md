# StoriesOnly

An iPhone app (iOS 17 or later) that opens instagram.com and hides the parts you don't want. For personal use.

- You log in on Instagram's own page. The app never reads, stores or sends your password, cookies or data.
- There is no analytics, and no private Apple APIs are used.
- It isn't made by or connected to Instagram. Instagram's terms may not allow changing how its site looks, so use it at your own risk.

## Install it on your iPhone with a free Apple ID

You need a Mac, your iPhone, a cable, and about 30–60 minutes. Most of that is the Xcode download.

### 1. Install Xcode

1. On your Mac, open the **App Store**, search for **Xcode**, and install it. You need version 16 or later. It's free, but several GB.
2. Open Xcode once. If it asks which platforms to install, tick **iOS**, then wait until it finishes.

### 2. Get the project

1. Open <https://github.com/hijonas-cloud/timberfall>. If the app isn't on the main branch yet, choose the branch `claude/laughing-einstein-km2x87` in the branch menu at the top left.
2. Click the green **Code** button, then **Download ZIP**. Double-click the ZIP to unpack it.
3. Open the folder **StoriesOnly** and double-click **StoriesOnly.xcodeproj**.

### 3. Add your Apple ID

1. In Xcode's menu bar, choose **Xcode → Settings → Accounts**.
2. Click **+**, choose **Apple ID** (or **Apple Account**), and sign in. A normal free account is enough.

### 4. Sign the app

1. In the left column, click the blue **StoriesOnly** icon at the very top.
2. Under **Targets**, choose **StoriesOnly**, then open the tab **Signing & Capabilities**.
3. Tick **Automatically manage signing**. For **Team**, choose your name (**Personal Team**).
4. Change **Bundle Identifier** from `com.example.StoriesOnly` to something only you would use, such as `com.yourname.storiesonly`. Every app in the world needs its own.

### 5. Prepare your iPhone

1. Connect the iPhone to the Mac with the cable. Tap **Trust** on the iPhone and enter your code.
2. In Xcode, click the device name at the top of the window and choose your iPhone.
3. On the iPhone, open **Settings → Privacy & Security → Developer Mode** and turn it on. The iPhone restarts. If you don't see Developer Mode, do step 6 first, then come back.

### 6. Run it

1. Click the **▶** button at the top left in Xcode. The first time takes a few minutes. If your Mac asks for your password, that is to sign the app.
2. If the iPhone says **Untrusted Developer**, open **Settings → General → VPN & Device Management**, tap your Apple ID, and tap **Trust**. Then open the app.
3. Log in on Instagram's page. If a passkey doesn't work, choose password or a code instead.

### Every 7 days

With a free Apple ID, the app stops opening after 7 days. Connect the iPhone and click **▶** again. Don't delete the app first, and you'll normally stay logged in with your settings kept. A free account can have 3 such apps on an iPhone at a time.

## Using it

- **Settings:** tap the round button at the bottom right. Hold it for Home and Reload. It's out of the way while you watch a story or reel, or read a conversation. Swipe back from the left edge to return.
- **Presets:** *Stories Only*, *No Reels*, *Everything* and *Custom*. Changing any switch saves your choices as *Custom*.
- **Likes and comments** stay visible in *Stories Only*, because you only see them on posts you open yourself. There are switches for both.
- **Explore:** the Search tab still opens, because Instagram's search box is on that page. Only its suggestions are hidden.
- **Dark mode:** choose System, Light or Dark in Settings. If Instagram's page doesn't follow, use Instagram's own menu → *Switch appearance*.

## When something shows up again: update the rules

Instagram changes its site now and then. All rules are in one file: **`StoriesOnly/Resources/HidingRules.js`**.

**1. Find the rule.** In the app, go to the page with the problem, then open Settings → **Debug**. A rule that says "Now 0" on a page where it should hide something is the one to fix. A red message means there is a mistake in the rule.

**2. Look at the page.**
1. On the iPhone, open the Settings app and go to Safari's settings (on newer versions, under **Apps**) → **Advanced**. Turn on **Web Inspector**.
2. On the Mac, open Safari → **Settings → Advanced**, and turn on **Show features for web developers**.
3. Connect the cable and open the page in StoriesOnly on the iPhone. On the Mac, open Safari's **Develop** menu, choose your iPhone, then the Instagram page under StoriesOnly.
4. Click the target icon in the inspector, then tap the unwanted item on the iPhone. The inspector shows its code. Turn the matching switch off first if the item is hidden.

**3. Pick something stable.** Look for a link (`href`), `role` or `aria-label`. Avoid class names such as `x1i10hfl`, because they change all the time.

**4. Change the rule.** For example, if the Reels link became `/clips/`, add one line to `css`:

```js
css: ['a[href="/reels/"]', 'a[href="/clips/"]'],
```

To block the page as well, add a route in part 3 of the file:

```js
{ id: "url-clips", setting: "reelsTab", path: /^\/clips(\/|$)/ },
```

If a text in your language isn't recognised, add it to the lists in part 1.

**5. Install again.** Click **▶** in Xcode. Press **⌘U** to run the tests. They check the rules on made-up pages, and that Instagram's real login page still opens.

A mistake in one rule only stops that rule. If the whole file can't be read, Instagram opens normally with nothing hidden, and Debug shows the line number.

## What's where

| File or folder | What it does |
| --- | --- |
| `Resources/HidingRules.js` | What to hide and block. The one to edit |
| `Resources/Engine.js` | Applies the rules inside the page |
| `Web/BrowserModel.swift` | The web view: loading, blocking, messages from the page |
| `Web/LinkPolicy.swift` | Which links open in the app and which in Safari |
| `Web/RuleEngine.swift` | Loads the two JavaScript files |
| `Settings/` | Switches, presets and the time limit |
| `Screens/` | Everything you see that isn't Instagram |
| `StoriesOnlyTests/`, `StoriesOnlyUITests/` | Automatic tests |

## Known limits

- **Not tested while logged in.** The rules were written without seeing a logged-in account, so expect to adjust one or two. Start with the Debug screen.
- **Ads between stories** are not hidden. Removing them could break the story viewer.
- **Sponsored and suggested posts** are recognised partly by words. Languages missing from part 1 of the rules file may let some through.
- **A shared Reel** opens alone when Instagram opens it as its own page. If Instagram shows it in another way, the rules may need a change.
- **Time limit** counts only while the app is open on screen. It's a reminder, not a lock.
