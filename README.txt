NECTOR FOR PC  (Windows, Visual Studio 2013, MySQL 5.5)
=======================================================
Same app as the iPhone version: 56 lessons + 15 practical lessons, 79-question quiz,
calculator for all instruments, practice trading terminal, profile.
Accounts and progress are stored in a MySQL 5.5 database instead of on the phone.

Needs: Windows 7 SP1 or newer with .NET Framework 4.5, MySQL Server 5.5, Visual Studio 2013.


STEP 1 - CREATE THE DATABASE (MySQL command line client)
---------------------------------------------------------
Option A - inside the client:
  1. Start menu > MySQL 5.5 Command Line Client, type the root password.
  2. At the mysql> prompt type (use forward slashes, change the path to where you unzipped):
         source C:/NectorPC/sql/nector.sql
  3. Check it worked:
         USE nector;
         SHOW TABLES;
     You should see: lessons_done, practical_checks, users.

Option B - double-click sql\load_database.bat and enter the root password.

The script is safe to run again. It also creates a limited MySQL user "nector"
(password NectorPass_2013) that the app uses. To change the password, edit the GRANT line in
nector.sql before running it, and the same password in Nector\App.config.


STEP 2 - GET THE MYSQL CONNECTOR DLL (one file, no NuGet needed)
-----------------------------------------------------------------
Visual Studio 2013's NuGet is too old to reach nuget.org, so get the file by hand:
  1. In your browser open:   https://www.nuget.org/api/v2/package/MySql.Data/6.9.12
     A file MySql.Data.6.9.12.nupkg downloads.
  2. Rename it to MySql.Data.6.9.12.zip and open it (right-click > Extract All).
  3. Copy   lib\net45\MySql.Data.dll   into the folder   Nector\lib\   of this project
     (next to the file PUT_MySql.Data.dll_HERE.txt).
Alternative: install "MySQL Connector/Net 6.9.x" from dev.mysql.com; the project then finds it
automatically. Use 6.9.x only. Version 8.x does not support MySQL 5.5 or .NET 4.5.


STEP 3 - BUILD IN VISUAL STUDIO 2013
-------------------------------------
  1. Open Nector.sln.
  2. Build > Build Solution. If it fails, open View > Error List and read the first error.
  3. Press F5. Click "New here? Create an account", then log in.
     Nector.exe is created in Nector\bin\Debug\ only after a successful build.


SHORTCUT: double-click get_dlls.bat (needs internet). It downloads MySql.Data.dll (step 2)
and the WebView2 files (step 4) and puts them in the right folders. Then do step 3 (build).

STEP 4 - TERMINAL INSIDE THE APP (Microsoft Edge WebView2)
-----------------------------------------------------------
The Trade tab shows the terminal inside the Nector window. Without this step it falls back to a
button that opens the terminal in your browser.
  1. Windows 10/11 normally already has the "WebView2 Runtime". If not, install the Evergreen
     Runtime from https://developer.microsoft.com/microsoft-edge/webview2/
  2. In your browser open https://www.nuget.org/packages/Microsoft.Web.WebView2 and click
     "Download package". Rename the .nupkg to .zip and extract it.
  3. Copy these files into Nector\lib\webview2\ of this project:
       lib\net462\Microsoft.Web.WebView2.Core.dll       -> Nector\lib\webview2\
       lib\net462\Microsoft.Web.WebView2.WinForms.dll   -> Nector\lib\webview2\
       runtimes\win-x64\native\WebView2Loader.dll      -> Nector\lib\webview2\x64\
       runtimes\win-x86\native\WebView2Loader.dll      -> Nector\lib\webview2\x86\
     (If the package has no net462 folder, use the highest net4xx folder it has.)
  4. Rebuild. The build copies them next to Nector.exe. The DLLs are loaded at run time, so the
     project still builds if you skip this step.

IF SOMETHING GOES WRONG
-----------------------
"Cannot use the MySQL database": the MySQL service is not running (Start > services.msc > MySQL55),
   Step 1 was not done, or the connection string in Nector\App.config (Nector.exe.config next to the exe)
   has the wrong server or password.
"Could not read the lesson files": the Data folder must sit next to Nector.exe (the build copies it).
Trade tab shows 'built-in terminal could not start': do Step 4 (WebView2 DLLs + Runtime). The old
   Internet Explorer control cannot run the terminal, which is why WebView2 (Edge) is used.


DIFFERENCES FROM THE IPHONE APP
-------------------------------
- No Face ID lock; accounts live in MySQL, so a server on another PC can be shared (edit App.config).
- The trading terminal runs inside the app (WebView2). Its practice account is saved in
  %LOCALAPPDATA%\Nector\WebView2, not in MySQL.
- Passwords are salted and hashed with PBKDF2 (20,000 rounds); five wrong logins block
  the login for 30 seconds. There is no password reset.
- Education only, not financial advice.


ILLUSTRATED LESSONS AND TERMINAL INSIDE THE APP
-----------------------------------------------
The illustrated lessons (Learn tab) and the practice terminal (Trade tab) both open inside Nector, never in a browser.
The first time you open either tab, Nector offers a one-time download of the Edge WebView2 files (about 10 MB) and, only if
your PC lacks it, the Microsoft WebView2 Runtime. Press Yes and wait; no manual steps are needed.
The files are kept in %LOCALAPPDATA%\Nector\wv2. If you already did Step 4 by hand, nothing is downloaded.
Lesson files: Data\lesson_viewer.html and Data\lessons\*.js (they work offline).


SIGNALS TAB (chat bot for 1-minute BUY / SELL readings)
-------------------------------------------------------
Open the Signals tab, then type  key YOUR_TWELVE_DATA_KEY  once (free key from twelvedata.com).
The key is saved in %LOCALAPPDATA%\Nector\twelvedata.key. Then type a pair, e.g.  EUR/USD,  gold,  GBPUSD USDJPY,  or  scan.
The bot reads the last 120 one-minute candles and votes with 5 indicators (EMA 9/21, price vs EMA 50, MACD, RSI 14, Bollinger Bands).
3 or more agreeing = BUY or SELL, otherwise WAIT. It is an indicator reading, not a prediction, and needs internet.
The free Twelve Data plan allows about 8 requests per minute, so scan (7 pairs) can be run about once a minute.

SCREENSHOTS IN THE SIGNALS TAB
------------------------------
You can send the bot a picture of any chart (any broker, any pair, any timeframe) instead of using Twelve Data:
  - press the Screenshot button and pick a PNG/JPG, or
  - take a screenshot (Windows: Win+Shift+S), click the message box and press Ctrl+V, or
  - drag a picture file onto the Signals tab.
A preview appears; add an optional note (for example "EUR/USD 5 minute") and press Send.
The first time, type  claudekey YOUR_ANTHROPIC_KEY  (create one at console.anthropic.com > API keys). It is saved in
%LOCALAPPDATA%\Nector\anthropic.key. The picture is sent to the Claude API to be read; nothing else leaves your PC.
The answer is BUY, SELL or WAIT plus the reasons. It is a reading of the picture, not a prediction.

TERMINAL ERROR "load an assembly from a network location"
---------------------------------------------------------
Fixed: App.config now has <loadFromRemoteSources enabled="true" /> and the app removes the Windows "downloaded
from the internet" mark from the WebView2 DLLs. Rebuild (Build > Rebuild Solution) so Nector.exe.config is refreshed.

OLYMP TRADE TAB
---------------
The Olymp Trade tab opens the Olymp Trade web platform inside Nector. Sign in on Olymp Trade's own page (Nector never
sees your password; your login is kept by the embedded browser in %LOCALAPPDATA%\Nector\WebView2). Open the pair and
timeframe you want and press "Analyze this chart": Nector takes a picture of the chart area and the screenshot reader
(same Anthropic key as the Signals tab, set once with  claudekey ...) answers BUY, SELL or WAIT with reasons.
Keep the Nector window visible and not covered by other windows while it reads. Nector never places trades.


UPDATE - TRADE HISTORY AND TWO-SOURCE CHECK
-------------------------------------------
1. Run sql\nector.sql again (it is safe to repeat). It adds the new "trades" table. Then rebuild Nector.
2. Olymp Trade tab > History button (next to Won / Lost) shows every BUY / SELL with its result and the win rate.
   Won / Lost results now live in MySQL, not in a file. Any copy of Nector that uses the same MySQL database
   and the same account shows the same history (the window refreshes itself every 5 seconds).
   To use a second PC: set server=<IP of the PC that holds MySQL> in Nector.exe.config on that PC and allow
   the 'nector' user from that address in MySQL.
   The old signals.csv is copied into the database once, then renamed signals.csv.imported.
3. For a pair from Scan / the pair list, ENTER NOW is only given when Twelve Data AND the chart on screen both
   still show the same BUY / SELL. A cancel now says which source disagreed and why. Keep the Olymp tab in
   front with the same pair open on a 1m chart.
4. Twelve Data readings now ignore the candle that is still forming, like the screen reader does.
5. Olymp Trade tab > Pairs button: tick the pairs the scan should visit (only ones you can open in Olymp Trade).
   The choice is saved in %LocalAppData%\Nector\watch.txt. Delete that file to go back to the default list.
6. New login screen: a desk lamp with a swinging cord. Click the cord (or press Space) to light the lamp; the log-in card
   appears. Creating an account now needs only name, email and password (no confirm field).

SEVERAL TWELVE DATA KEYS
------------------------
Signals tab:  key KEY1 KEY2 KEY3   adds keys (typing more later adds to the list).
keys   lists them.   removekey 2   removes number 2.
Nector uses them in turn and skips any that is out of credits or refused.
One scan still has to fit in one key (8 pairs at most on the free plan).



TWO TRADING SITES + AUTOMATIC PAIR SET-UP
-----------------------------------------
Olymp Trade and MetaTrader 5 each have their own saved login (separate browser profiles), and both open
when Nector starts and stay open. Log in to each one once; the login is remembered.
(MetaTrader 5 now has its own profile, so log in to it once more after updating.)

When the scan gives GET READY for a pair, that pair is opened on BOTH sites by itself:
  Olymp Trade: the asset list is opened, the pair is searched and picked.
  MetaTrader 5: the symbol is selected in Market Watch and its order window opens.
Nector never presses Buy / Sell / Up / Down. You still place the trade yourself.
The button "Set up pair: ON / off" in each tab switches this on or off for that tab.
