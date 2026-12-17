/* Lessons 17-33 */
L(17,{lead:"Currencies move on the health and policy of economies. Fundamental analysis is the habit of watching the news that changes expectations about those things.",blocks:[
["h","The big five drivers"],
["cards",[["Interest rates","Higher rates attract money, so a currency tends to rise when rate hikes are expected.",K_ACC()],["Inflation","Rising prices push central banks to raise rates (currency up), falling prices to cut.",K_WARN()],["Jobs","Strong employment signals a strong economy and possible rate rises.",K_BLUE()],["GDP","The size of the economy growing or shrinking.",K_PUR()],["Central bank words","Speeches and statements often move prices more than the numbers.",K_DN()]]],
["clip","news"],
["h","Expectation is everything"],
["p","Markets already know the forecast before the data arrives, so the price moves on the <b>difference</b> between the result and the forecast. If US jobs come out at 150,000 and the forecast was 140,000, the dollar usually rises. If it comes out at 150,000 but the forecast was 190,000, the dollar usually falls even though the number sounds good."],
["ex","Forecast for US inflation: 3.0%. Result: 3.4%. Traders now expect the Fed to keep rates higher for longer, so the dollar jumps within seconds. Next month the same 3.4% would barely move prices, because it is now expected."],
["mist",["Trading the headline instead of the surprise.","Holding a trade through high-impact news with a tight stop and a large lot.","Ignoring the calendar entirely."]],
["key",["Watch interest rates, inflation, jobs, GDP and central bank statements.","Price reacts to results compared with expectations.","Know when the big news is due."]]]});

L(18,{lead:"Risk management means deciding how much you can lose before you enter, and then letting that number fix the size of your position. It is the single most important lesson in the course.",blocks:[
["h","The formula"],
["p","<b>Lots = money risked &divide; (stop in pips &times; pip value per lot)</b>. First decide the money you will risk (usually 0.5% to 1% of your account), then where the stop must go to prove your idea wrong, then calculate the lot size that makes the loss equal to the amount you chose."],
["fig","posCalc",{},"Position size calculator: change any number"],
["ex","Account $5,000, risk 1% = $50. Stop 50 pips on EUR/USD ($10 per pip per lot). Lots = 50 &divide; (50 &times; 10) = 0.10 lot. If the stop was 25 pips, you would trade 0.20 lot and still risk $50. The money at risk stays the same; the size changes."],
["h","Stack it up"],
["list",["Risk 0.5% to 1% per trade.","Limit all open trades together to something like 3% to 5%.","Stop for the day if you lose 2% to 3%."]],
["mist",["Choosing the lot size first and the stop later.","Moving the stop further away to avoid a loss.","Risking 10% or 20% of the account because &ldquo;this one is a sure thing&rdquo;."]],
["key",["Decide the money at risk before every trade.","Lots = risk &divide; (stop pips &times; pip value).","A wider stop means a smaller position, never a bigger risk."]]]});

L(19,{lead:"Reward-to-risk compares how much you can win with how much you risk. Good ratios let you be wrong most of the time and still make money.",blocks:[
["fig","rrWin",{},"How often do you need to win?"],
["h","Reading the ratio"],
["p","Risking 20 pips to gain 40 is a reward-to-risk of 1:2. Winning only 34 out of 100 trades with that ratio makes 34 &times; 40 = 1360 pips and loses 66 &times; 20 = 1320 pips: slightly profitable before costs. The break-even win rate is <b>1 &divide; (1 + ratio)</b>: 50% at 1:1, 33% at 1:2, 25% at 1:3."],
["h","Don't chase huge ratios"],
["p","A 1:5 target needs price to travel much further, so your win rate drops. The best ratio is the one your strategy actually delivers over many trades. Set the target at a logical level (the next support or resistance), then check that the ratio is at least 1:1.5 to 1:2 before taking the trade."],
["ex","Entry 1.1000, stop 1.0980 (20 pips), nearest resistance 1.1045 (45 pips away). Ratio = 45 &divide; 20 = 1:2.25. The trade is worth taking if the setup is good. If the next resistance were only 15 pips away, the ratio would be 1:0.75 and you would skip it."],
["mist",["Taking trades with a ratio below 1:1 and a win rate under 60%.","Moving the take profit closer after a fear of losing profits.","Forgetting spread and commission, which raise the break-even win rate."]],
["key",["Ratio = potential reward &divide; risk.","Break-even win rate = 1 &divide; (1 + ratio).","Take only trades where the maths works with a realistic win rate."]]]});

L(20,{lead:"The same market looks different on different chart sizes. Looking at three time frames, from big to small, keeps you trading with the main flow and entering with precision.",blocks:[
["fig","mtf",{},"Zoom from the daily chart down to the entry"],
["h","The top-down method"],
["steps",[["D1","Direction","Pick the big trend. This decides whether you only look for buys or only for sells."],["H1","Setup","Find the pullback, level or pattern that offers a trade in that direction."],["M5","Entry","Use the smaller chart to time the entry and set a tight stop."]]],
["p","Common sets: D1 &rarr; H1 &rarr; M5 for short-term traders, W1 &rarr; D1 &rarr; H4 for swing traders. Use a ratio of about 4 to 6 between the charts. If the signals on the charts disagree, the trade is weaker: either skip it or reduce the size."],
["ex","The daily chart shows an uptrend above the 200 EMA. On H1 price pulls back to support at 1.0950. On M5 a bullish engulfing candle forms with a 12 pip stop and 30 pip target. The M5 entry alone could look random; with the daily and H1 context it has a reason."],
["mist",["Picking a direction from the 5 minute chart and ignoring the daily.","Using too many time frames and finding contradictions to justify any trade.","Changing the time frame after a loss to find a different story."]],
["key",["Higher chart for direction, middle for the setup, lower for the entry.","Keep a ratio of 4 to 6 between charts.","Conflicting charts mean a weaker trade."]]]});

L(21,{lead:"Price action reads the story of the chart directly: where the swings are, when they break and where traders may have left their orders. It is about structure, not indicators.",blocks:[
["tabs",["bos","choch","sweep","fvg"]],
["h","The vocabulary"],
["table",["Term","Meaning"],[["Swing high / low","A peak or trough with lower / higher candles on both sides"],["BOS","Break of structure: price breaks a swing in the trend direction, the trend continues"],["CHoCH","Change of character: price breaks a swing against the trend, a possible reversal"],["Liquidity sweep","A quick poke through obvious highs or lows that triggers stops, then reverses"],["Imbalance / FVG","A fast move that leaves a gap between candle 1 and candle 3"]]],
["note","Supply and demand zones, order blocks and liquidity ideas are <b>interpretations</b>, and traders disagree on how to draw them. Write down exact rules, test them on past charts, and see whether they hold up before you risk money."],
["ex","An uptrend breaks above the last swing high (BOS). Price pulls back into the gap left by the strong move (a fair value gap). A bullish candle forms inside the gap. You buy with the stop under the swing low and a target at the next highs."],
["mist",["Marking too many zones until everything seems to work.","Treating every wick as a stop hunt.","Ignoring the higher-time-frame trend."]],
["key",["Read swing highs and lows, breaks and retests.","BOS = trend continues; CHoCH = possible reversal.","Many price-action ideas are subjective, so define and test them."]]]});

L(22,{lead:"A strategy is a set of written rules for entering, exiting and sizing. There are four classic families, and each fits a different kind of market.",blocks:[
["tabs",["s_pull","s_break","s_range"]],
["h","Choose by market type"],
["table",["Strategy","Best when","Danger"],[["Trend following","A clear trend with pullbacks","Whipsaws in ranges"],["Breakout","Price compressed in a range","False breakouts"],["Range","Clear support and resistance, no trend","A breakout that does not stop"],["News","High-impact data","Slippage, widened spreads"]]],
["h","Trading styles"],
["cards",[["Scalping","Trades last seconds to minutes. Needs low spreads and fast execution."],["Day trading","Closes everything before the day ends."],["Swing trading","Holds days to weeks. Fits people with jobs."],["Position trading","Weeks to months, follows large trends."]]],
["ex","You have a day job in Kampala. Swing trading on the H4 and daily charts suits you: you check the market twice a day, place orders with stops and take profits, and avoid sitting at the screen all evening."],
["mist",["Switching strategies after two losses.","Using a style that does not match your schedule.","Trading a strategy in the wrong market type."]],
["key",["Strategies are rule sets, not hunches.","Match the strategy to trend or range.","Choose a style that fits your life."]]]});

L(23,{lead:"Some pairs move together, some in opposite directions. If you ignore that, you can think you are diversified when you are really taking the same risk twice.",blocks:[
["fig","corr",{},"See what correlation looks like"],
["h","The usual suspects"],
["cards",[["Together (+)","EUR/USD and GBP/USD, AUD/USD and NZD/USD",K_ACC()],["Opposite (&minus;)","EUR/USD and USD/CHF (strongly), gold and the dollar",K_DN()],["Weak or changing","Everything else. Correlation shifts over months."]]],
["h","What to do about it"],
["list",["Count strongly correlated trades as <b>one</b> position and split your risk between them.","Buying EUR/USD and selling USD/CHF is the same bet twice, not a hedge.","Buying EUR/USD and buying USD/CHF almost cancels out: you pay two spreads for no exposure."]],
["ex","You buy EUR/USD and GBP/USD, each risking 1%. Both depend on the dollar, so one move in the US data can hit both stops: you effectively risked about 2%. With correlation, you should risk 0.5% on each."],
["mist",["Counting correlated trades as separate bets.","Assuming correlations never change.","Opening many pairs to look diversified."]],
["key",["EUR/USD and GBP/USD move together; EUR/USD and USD/CHF move opposite.","Correlated trades multiply risk.","Check on the daily chart over 3 to 6 months."]]]});

L(24,{lead:"Every currency has an interest rate. Holding a pair overnight pays or charges you the difference. That is swap, and carry trades try to earn it on purpose.",blocks:[
["h","How swap works"],
["p","When you buy a pair you hold the base currency and borrow the quote. If the base pays higher interest than the quote, you earn a positive swap each night. If it pays less, you pay. At most brokers swap is applied at the daily rollover, and Wednesday often counts three days to cover the weekend."],
["fig","carry",{},"Carry trade: the slow income and the sudden loss"],
["ex","You buy AUD/JPY while Australian rates are around 4% and Japanese rates near 0%. You earn roughly the difference as swap every night. After four months the swap has paid several hundred dollars on a large position. Then markets panic and AUD/JPY falls 5%, wiping out a year of swap in a few days."],
["mist",["Choosing pairs only for positive swap.","Using high leverage on a carry trade.","Not checking the broker's swap table before holding overnight."]],
["key",["Swap = interest difference between the two currencies, applied overnight.","Carry trades earn it but can lose heavily if exchange rates fall.","Always check your broker's swap rates."]]]});

L(25,{lead:"Currencies do not live alone. Gold, oil, bond yields and shares often move first, and they can warn you what currencies may do next.",blocks:[
["fig","diagram",{type:"hub",center:"The US dollar",items:["Bond yields up &rarr; dollar often up","Gold up &rarr; dollar often down","Fear in shares &rarr; dollar, yen, franc up","Oil up &rarr; CAD and NOK often up"]},"Common links"],
["fig","riskMood",{},"Risk-on, risk-off"],
["h","Sentiment: what is everyone doing?"],
["p","Sentiment shows how traders are positioned. The CFTC's <b>COT report</b> shows futures positions, with a delay of several days. Extreme one-sided positioning can warn of a reversal, but it is slow and crowded markets can stay crowded."],
["ex","US 10-year yields climb for two weeks while USD/JPY rises with them. When yields stall, you watch USD/JPY for signs of stalling too. The bond market gave the first clue."],
["mist",["Treating a link as a rule. Relationships weaken and reverse.","Using the COT report for timing."]],
["key",["Watch gold, oil, bond yields and shares.","Risk-on favours AUD, NZD, CAD; risk-off favours USD, JPY, CHF and gold.","Use these as context, not signals."]]]});

L(26,{lead:"A trading plan is a written rulebook you agree with yourself while calm, so that you do not invent decisions while excited or scared.",blocks:[
["h","What goes in it"],
["steps",[["1","What you trade","Pairs, time frames and sessions you will trade, and which you will never trade."],["2","How you enter","Exact conditions. If you cannot write it, you cannot test it."],["3","How you exit","Stop loss, take profit and when you move to break even."],["4","How much you risk","Per trade, per day and per week, and when you stop."],["5","What you do after","Journal, review, never revenge trade."]]],
["fig","checklist",{items:["I have written the pairs and sessions I trade.","My entry rules are precise enough that another person would find the same trades.","I know my stop, target and size before I click.","My risk per trade and daily loss limit are written down.","I know the news times today.","I will journal this trade whatever the result."],rule:"All yes: the trade follows the plan."},"A plan you can tick"],
["ex","Plan: EUR/USD and GBP/USD, H1 chart, trade 14:00 to 19:00. Enter on a pullback to the 20 EMA when the daily trend is up. Risk 1%. Stop under the swing low. Target 2R. Stop trading for the day after two losses or 2% down."],
["mist",["A vague plan like &ldquo;buy support&rdquo;.","Breaking the plan after a loss.","Changing the rules during a trade."]],
["key",["Write pairs, times, entry, stop, target and risk.","Set a daily loss limit.","Follow it exactly, every time."]]]});

L(27,{lead:"A strategy that looks good in your head means nothing until it survives tests. Backtests ask &ldquo;would it have worked?&rdquo; and forward tests ask &ldquo;does it work now?&rdquo;.",blocks:[
["fig","overfit",{},"The trap of tuning rules to the past"],
["steps",[["1","Write exact rules","No judgement calls."],["2","Backtest 100+ trades","Include spread, commission and slippage."],["3","Check the results","Win rate, average win, average loss, drawdown."],["4","Test on unseen data","Rules tuned on 2020 must also work in 2022."],["5","Forward test on demo","Trade it live, with fake money, for weeks."]]],
["ex","You backtest a moving-average crossover and get 70% wins after tuning 12 settings. On a new year the result is 38%. You tuned the noise. A simpler version with 2 settings gave a smaller but stable result across both years, so that one is the better candidate."],
["mist",["Testing 20 trades and trusting the result.","Optimising until the curve looks perfect.","Ignoring costs. A scalping system can vanish after spread."]],
["key",["Test at least 100 trades, with costs.","Avoid curve fitting; keep rules few.","Always finish with a demo forward test."]]]});

L(28,{lead:"Expectancy is the average amount you win or lose per trade, measured in R (units of risk). If it is positive over many trades, the system works; if not, no amount of luck lasts.",blocks:[
["h","The formula"],
["p","<b>Expectancy = (win rate &times; average win) &minus; (loss rate &times; average loss)</b>. Measure wins and losses in R, where 1R is the amount you risked. If you win 40% of the time with an average win of 2R and lose 60% of the time at 1R, expectancy = 0.4 &times; 2 &minus; 0.6 &times; 1 = <b>+0.2R per trade</b>."],
["fig","equitySim",{},"Same system, eight different luck sequences"],
["ex","With +0.2R and a 1% risk, 100 trades are expected to make about 20R, or +20% of the account before costs. Individual sequences vary a lot: some start with 8 losses in a row. Expectancy only shows itself over many trades."],
["mist",["Judging a system on ten trades.","Ignoring that a high win rate with big losses can be negative.","Raising the risk because expectancy is positive."]],
["key",["Expectancy = win% &times; average win &minus; loss% &times; average loss.","Measure in R.","Even good systems have long losing streaks."]]]});

L(29,{lead:"Drawdown is the fall from your highest equity. It is where accounts are lost, because every loss makes the climb back steeper.",blocks:[
["fig","ddCurve",{},"The cruel arithmetic of recovery"],
["table",["Loss","Gain needed to recover"],[["10%","11.1%"],["20%","25%"],["30%","42.9%"],["50%","100%"]]],
["h","What to do in a losing period"],
["list",["Cut your risk per trade in half after a defined drawdown, for example 5%.","Stop and review your journal after 10% down.","Return to normal size only after steady gains."]],
["ex","Account $10,000. A bad month leaves you at $8,000 (20% down). To recover you need $2,000 on $8,000: a 25% gain, more than the loss. If you had cut your risk to 0.5% after the first 10% drop, the same losing run would have cost less."],
["mist",["Increasing risk to win it back faster.","Ignoring the drawdown until the account is half gone."]],
["key",["Drawdown = fall from the equity peak.","A 20% loss needs a 25% gain; 50% needs 100%.","Reduce risk when losing."]]]});

L(30,{lead:"A journal turns your trading from memory into data. Without it, you repeat the same mistakes and cannot tell what actually works.",blocks:[
["h","What to record"],
["table",["Date","Pair","Setup","Entry","Stop","Exit","Result","Emotion"],[["Mon 10:15","EUR/USD","Pullback to 20 EMA","1.0920","1.0895","1.0971","+2.0R","Calm"],["Tue 15:40","GBP/USD","Breakout","1.2710","1.2685","1.2685","&minus;1.0R","Rushed, moved my stop"],["Thu 08:30","USD/JPY","Range reversal","150.40","150.80","150.10","+0.75R","Bored"]]],
["p","Add a screenshot of the entry and the exit. The emotion column feels silly until you see that most of your worst trades are labelled the same word."],
["h","The weekly review"],
["steps",[["1","Count rule breaks","Trades that broke the plan matter more than trades that lost."],["2","Find the patterns","Best pair, best session, best setup."],["3","Cut what loses","Stop trading setups or hours with negative results."]]],
["ex","After 30 trades you find that all your losses come after 18:00 and all your best results come in the London morning. You stop trading the evening. The journal just added half a point of expectancy without a new indicator."],
["mist",["Recording only the winners.","Skipping the emotion column.","Never reviewing."]],
["key",["Record date, pair, reason, entry, exit, result, screenshot and emotion.","Review weekly.","Fix repeated mistakes before looking for new strategies."]]]});

L(31,{lead:"Most losses come from the person, not the chart. Fear, greed, revenge and boredom make good traders break good rules.",blocks:[
["fig","diagram",{type:"cycle",center:"Emotional loop",items:["A loss","Anger and the urge to win it back","Bigger size, no plan","A bigger loss","Fear and doubt"]},"How one loss becomes a blown account"],
["cards",[["Fear","Closing winners too early, skipping valid setups.",K_BLUE()],["Greed","Moving targets, adding to size, ignoring stops.",K_WARN()],["Revenge","Trading to recover a loss, usually larger and worse.",K_DN()],["Overtrading","Taking marginal setups because you are bored.",K_PUR()]]],
["h","Practical defences"],
["list",["A daily loss limit. When you hit it, close the platform.","Fixed risk per trade, so no single trade matters much.","A pre-trade checklist (lesson 54).","Sleep, breaks and no trading when angry or tired."]],
["ex","You lose 1% on a trade and feel the urge to &ldquo;get it back now&rdquo;. Your plan says stop after two losses. You take the second loss (2% down), close the platform and journal how you felt. That discipline saved the account from the third and fourth trade that would have been impulsive."],
["mist",["Increasing size after a loss.","Trading without a daily limit.","Treating a rule as optional because &ldquo;this setup is special&rdquo;."]],
["key",["Fear, greed, revenge and overtrading are the main enemies.","Use fixed risk and a daily loss limit.","Stop for the day when the limit is reached."]]]});

L(32,{lead:"A trading robot follows rules without emotion and never sleeps. But it does exactly what you tell it, including your mistakes.",blocks:[
["fig","diagram",{type:"chain",items:["Write the rules","Code or buy the robot (MQL4 / MQL5)","Backtest with real costs","Forward test on demo","Go live small","Monitor and stop it when it fails"]},"Robot life cycle"],
["h","Pros and cons"],
["table",["Pros","Cons"],[["No emotions","Needs testing and maintenance"],["Trades while you sleep","Markets change, so robots stop working"],["Exact rule execution","Bugs and VPS or internet failures"]]],
["note","Be very suspicious of robots sold with guaranteed profits, screenshots of huge returns or &ldquo;secret algorithms&rdquo;. Nobody sells a money machine for $99. Ask for a verified live track record over years, with the broker's statement, not a screenshot."],
["ex","You find a robot advertised at &ldquo;+400% in 3 months&rdquo;. Its results come from a backtest on a demo account with zero spread. On a live account with real spread it loses money within weeks. The sale was the business."],
["mist",["Running a purchased robot live without testing.","Trusting backtest screenshots.","Using martingale (doubling after losses). It looks great until it ruins you."]],
["key",["MetaTrader robots are written in MQL4 or MQL5.","Test carefully; start small.","Guaranteed-profit robots are scams."]]]});

L(33,{lead:"Prop firms lend you a funded account if you pass their challenge. It can be a real route, but the rules are strict and most people fail.",blocks:[
["h","How it works"],
["steps",[["1","Pay the challenge fee","A one-time fee for a simulated account."],["2","Hit the profit target","For example 8% to 10% without breaking rules."],["3","Respect the limits","Daily loss limit (often 4% to 5%) and total drawdown (often 8% to 10%)."],["4","Get funded","You keep a share of profits, typically 70% to 90%."]]],
["fig","diagram",{type:"chain",items:["Pay the fee","Hit the target","Obey daily and total loss limits","Get funded","Withdraw your share"],loop:false},"The prop challenge route"],
["note","Many challenge accounts are simulated, and the firm earns from fees. Read every rule: news restrictions, minimum trading days, consistency rules and payout conditions."],
["h","Taxes and records"],
["p","Keep a record of deposits, withdrawals and profits. Profits from trading may be taxable. Ask the <b>Uganda Revenue Authority</b> or a tax adviser what applies to you and how to declare it."],
["ex","A $100 challenge on a $10,000 account has a 5% daily loss limit ($500). A trader risks 3% on one trade, loses, and then 2.5% on a second the same day. The account is disqualified within minutes, even though the total drawdown was small."],
["mist",["Paying for several challenges, failing, and paying again.","Not reading the rules.","Taking huge risks to hit the target."]],
["key",["Challenges charge fees and have strict rules; many people fail.","Trade the same plan; do not gamble to pass.","Keep records and ask URA or a tax adviser what you owe."]]]});
