/* Lessons 1-16 */
L(1,{lead:"Forex means foreign exchange: swapping one country's money for another's. It is the biggest financial market in the world, and you already take part in it every time you pay for something priced in dollars.",blocks:[
["h","Start with something familiar"],
["p","Imagine you fly from Entebbe to London. At the airport you hand over Ugandan shillings and receive British pounds. The price you got that day, for example how many shillings one pound costs, is an <b>exchange rate</b>. The forex market is that same transaction, happening everywhere, all the time, between banks, companies and traders."],
["fig","diagram",{type:"hub",center:"The forex market",items:["Central banks<br><small>manage a country's money</small>","Commercial banks<br><small>trade for clients and themselves</small>","Companies<br><small>pay suppliers, receive sales</small>","Funds and institutions<br><small>invest and hedge</small>","Individual traders<br><small>speculate on price changes</small>"]},"Who trades currencies"],
["h","Why it is open 24 hours a day"],
["p","There is no single building or exchange. Banks around the world trade directly with each other, so as one financial centre closes (Sydney, Tokyo, London, New York) the next one opens. The market is therefore open around the clock from Monday to Friday, and closed at the weekend. You will see in lesson 8 which hours are the busiest."],
["h","Why prices move"],
["p","A currency's price rises when more people want it than want to sell it. Demand comes from trade (an exporter needs shillings), from investors chasing higher interest rates, from fear (people buy safe currencies) and from central bank decisions. Those forces are what the rest of the course teaches you to read."],
["cards",[["Huge","More than seven trillion dollars changes hands every day, which makes prices smooth and trades easy to enter and exit."],["Decentralised","No single owner or exchange. Prices differ slightly between brokers."],["Two-way","You can profit when a currency rises <b>or</b> falls (lesson 4)."]]],
["ex","A Ugandan coffee exporter sells 100 tonnes to a buyer in Germany and is paid in euros. Her costs are in shillings, so she sells the euros and buys shillings. If the euro falls against the shilling before she converts, she receives less. Companies like hers use the forex market to <i>protect</i> themselves. Traders use the same market to <i>speculate</i>."],
["mist",["Believing forex is a quick way to get rich. Most individual traders lose money, and the course is about being in the small group that treats it as a skill.","Starting with real money before understanding the basics."]],
["key",["Forex is the exchange of currencies, open 24 hours a day on weekdays.","Banks, companies, funds and individuals all trade.","Prices move because of supply and demand, driven by trade, interest rates and fear.","Speculation is risky; education comes first."]]]});

L(2,{lead:"Currencies are always traded in pairs, because to buy one you must sell another. The pair tells you which is being priced and which is doing the pricing.",blocks:[
["h","Reading a pair"],
["p","In <b>EUR/USD = 1.1000</b> the first currency (EUR) is the <b>base</b> and the second (USD) is the <b>quote</b>. The price tells you how many units of the quote currency one unit of the base costs. So 1 euro costs 1.10 dollars. Try it below."],
["fig","pairBox",{},"Base and quote: change the price and the amount"],
["h","Buying and selling a pair"],
["p","When you <b>buy</b> EUR/USD you buy euros and sell dollars at the same time. You profit if the euro gets stronger against the dollar, so the price rises. When you <b>sell</b> EUR/USD you do the opposite."],
["h","Three families of pairs"],
["cards",[["Majors","Contain the US dollar. EUR/USD, GBP/USD, USD/JPY. Tightest spreads and most trading.",K_ACC()],["Crosses (minors)","No dollar. EUR/GBP, EUR/JPY, GBP/JPY. Slightly wider spreads.",K_BLUE()],["Exotics","One major and one currency of a smaller economy, for example USD/ZAR. Wide spreads and sudden moves.",K_WARN()]]],
["ex","GBP/USD is quoted 1.2700. That means 1 pound costs 1.27 dollars. If it rises to 1.2800, the pound became stronger and the dollar weaker, so a buyer of GBP/USD made money. If it falls to 1.2600, the opposite happened."],
["mist",["Mixing up base and quote. The first currency is always the one being bought when you click Buy.","Trading exotics as a beginner. The spread alone can eat a large share of a small profit."]],
["key",["The first currency is the base, the second is the quote.","The price shows how much quote currency one base costs.","Majors are the safest place to begin."]]]});

L(3,{lead:"Every price has two sides. You buy at the higher price and sell at the lower one, and the gap between them is how brokers get paid.",blocks:[
["h","Two prices, not one"],
["p","If you look at a quote such as EUR/USD 1.10000 / 1.10010, the lower number is the <b>bid</b> (what the market will pay you if you sell) and the higher is the <b>ask</b> (what you must pay to buy). The gap between them is the <b>spread</b>. In this example it is 0.00010, which is 1 pip."],
["fig","bidAsk",{},"Live demo: buy, then watch your result before price even moves"],
["h","The spread is a cost you pay at once"],
["p","Notice how a trade starts slightly negative? You bought at the ask but the price you could sell at right now is the bid. Until price moves in your favour by the amount of the spread, you are in the red. Tight spreads (0.1 to 1 pip on majors) cost little. Wide spreads (exotics, gold during news, the rollover hour) cost a lot."],
["h","Other costs"],
["p","Some accounts (usually ECN accounts) show a very small spread but charge a <b>commission</b> per lot. Always add the two together to compare brokers fairly. Holding positions overnight may add or subtract a <b>swap</b> (lesson 24)."],
["ex","Bid 1.10000, ask 1.10010. You buy 1 standard lot (100,000 EUR) at the ask. The spread of 1 pip costs about $10 immediately. On a micro lot (0.01) the same spread costs $0.10."],
["mist",["Choosing a broker on advertised &ldquo;zero commission&rdquo; without checking the spread.","Trading right before major news when spreads often jump."]],
["key",["You buy at the ask and sell at the bid.","Spread = ask minus bid, and it is paid the moment you enter.","Compare spread plus commission, not just one of them."]]]});

L(4,{lead:"Trading means choosing a direction. Buy if you think a pair will rise, sell if you think it will fall. Either way, the profit is the distance price moves in your favour.",blocks:[
["tabs",["long","short"]],
["h","Going long and going short"],
["p","<b>Long</b> means you buy first and sell later. <b>Short</b> means you sell first and buy back later. In forex both are equally easy because you are always swapping one currency for another: selling EUR/USD simply means selling euros for dollars."],
["h","What decides profit or loss"],
["list",["Buy: profit = exit price &minus; entry price","Sell: profit = entry price &minus; exit price","Multiply the pips by the pip value for your lot size (lesson 5)"]],
["ex","You buy EUR/USD 0.10 lot at 1.1006 and close at 1.1052. That is 46 pips. At $1 per pip for 0.10 lot, the profit is about $46. If you had sold at 1.1006 instead and the price rose to 1.1052, you would lose $46."],
["mist",["Opening a trade without a stop loss.","Buying simply because the price &ldquo;looks cheap&rdquo;. Cheap can get cheaper.","Closing profits quickly and letting losses run."]],
["key",["Buy if you expect the pair to rise; sell if you expect it to fall.","Profit is the pip distance in your favour times pip value.","Every trade needs a plan for being wrong."]]]});

L(5,{lead:"A pip is the small unit prices are measured in, and a lot is the size of your trade. Together they tell you how much money each price move is worth.",blocks:[
["h","The pip"],
["p","On most pairs a pip is the 4th decimal place (0.0001). On pairs with the Japanese yen it is the 2nd decimal (0.01). Brokers often show one more digit, called a <b>pipette</b>, worth a tenth of a pip."],
["fig","pipRuler",{},"Pips, pipettes and what a move is worth"],
["h","Lot sizes"],
["table",["Lot","Units","EUR/USD value of one pip"],[["Standard (1.00)","100,000","$10"],["Mini (0.10)","10,000","$1"],["Micro (0.01)","1,000","$0.10"]]],
["p","A beginner does not need to risk much to learn. A 0.01 lot with a 20 pip stop risks about $2, so mistakes cost pocket change."],
["ex","You buy 0.20 lot EUR/USD and the price moves 35 pips your way. One pip on 0.20 lot is $2, so you made 35 &times; $2 = <b>$70</b>."],
["mist",["Confusing pips with points or pipettes. Count the correct digit.","Using the same lot size for every trade instead of sizing from your stop (lesson 18)."]],
["key",["Pip = 0.0001, or 0.01 for yen pairs.","Standard 100,000 units, mini 10,000, micro 1,000.","EUR/USD pip value: $10, $1 and $0.10 per lot size."]]]});

L(6,{lead:"Leverage lets you control a large position with a small deposit. It multiplies your profits and your losses equally, and it is the main reason new traders lose their accounts.",blocks:[
["h","Margin is a deposit, not a cost"],
["p","When you open a trade the broker sets aside part of your balance as <b>margin</b>, like a security deposit. Leverage of 1:100 means every $1 of margin controls $100 of position. You get the margin back when the trade closes (plus or minus the result)."],
["fig","leverage",{},"Play with the numbers: when does a margin call arrive?"],
["h","The danger"],
["p","Leverage does not change how many pips price moves. It lets you hold a larger position, and a larger position turns small moves into big money. The safe approach is to decide how much you risk first (lesson 18) and treat leverage as just the tool that makes it possible."],
["ex","0.10 lot EUR/USD at 1.1000 is worth $11,000. At 1:100 the margin is $110. If price falls 100 pips against you, you lose $100. With a $1,000 account that is a 10% loss for a move that happens on a normal day."],
["mist",["Choosing the highest leverage and a large lot because &ldquo;it needs less money&rdquo;.","Ignoring margin level. If equity falls close to the used margin, the broker may close your trades (stop out)."]],
["key",["Margin = position value divided by leverage.","Leverage magnifies gains and losses equally.","Position size, not leverage, decides your real risk."]]]});

L(7,{lead:"An order is your instruction to the broker. Some orders act now; others wait for a price you choose, and a few protect an open trade automatically.",blocks:[
["h","Orders that open a trade"],
["table",["Order","What it does","Placed"],[["Market","Trade right now at the current price","-"],["Buy limit","Buy only if price falls to your level","Below the market"],["Sell limit","Sell only if price rises to your level","Above the market"],["Buy stop","Buy only if price rises through your level (breakout)","Above the market"],["Sell stop","Sell only if price falls through your level","Below the market"]]],
["tabs",["o_limit","o_stop"]],
["h","Orders that protect or close a trade"],
["cards",[["Stop loss (SL)","Closes your trade at a loss you decided in advance.",K_DN()],["Take profit (TP)","Closes your trade at a profit target.",K_ACC()],["Trailing stop","Moves the stop in your favour as price advances, never backwards.",K_WARN()]]],
["clip","o_trail"],
["ex","Price is 1.1000 and you believe 1.0970 is support. You place a buy limit at 1.0970, a stop loss at 1.0948 (22 pips below your entry) and a take profit at 1.1025. If price never reaches 1.0970, nothing happens and you lose nothing."],
["mist",["Placing a stop loss and moving it further away when price approaches.","Confusing limit and stop. Limit = better price than now. Stop = a break through a level.","Entering with no stop loss at all."]],
["key",["Limit orders wait for a better price; stop orders wait for a breakout.","Always set a stop loss and a take profit.","A trailing stop locks in profit as the trade moves your way."]]]});

L(8,{lead:"Currency trading follows the sun. Four main sessions open one after another, and the hours when two overlap are when prices move the most.",blocks:[
["fig","sessions",{},"Sessions on your clock (Uganda / Nairobi time)"],
["h","What each session is like"],
["cards",[["Sydney / Tokyo","Quieter. AUD, NZD and JPY pairs are most active. Prices often drift in a range.",K_PUR()],["London","The biggest centre. Most volume and big moves in EUR, GBP and CHF pairs.",K_BLUE()],["New York","USD news and volume. Busiest when it overlaps London.",K_ACC()]]],
["p","The London and New York overlap runs from roughly the afternoon to early evening in Uganda. Spreads are tight and moves are strong, so it is often the best time to trade EUR/USD, GBP/USD and gold. Clocks in Europe and the US change at different dates, so the exact hours move by an hour twice a year: use the switch above."],
["ex","You live in Kampala and have two hours in the evening. Trading EUR/USD between 15:00 and 19:00 puts you in the overlap, with active prices and the lowest spreads. Trading it at 23:00 means thin liquidity just after New York closes."],
["mist",["Trading a pair when its home market is closed: AUD pairs at the quietest hour for Australia, for instance.","Forgetting daylight saving changes."]],
["key",["Four sessions: Sydney, Tokyo, London, New York.","The London/New York overlap is the most active.","Trade a pair when its markets are open."]]]});

L(9,{lead:"A broker holds your money and executes your trades, so the choice matters more than almost any strategy. Start by checking who regulates them, and never skip that step.",blocks:[
["fig","diagram",{type:"chain",items:["1. Find the licence","2. Verify it with the regulator","3. Compare costs","4. Test on a demo","5. Deposit a little","6. Test a withdrawal"]},"A safe route to choosing a broker"],
["h","Check these before you deposit"],
["fig","checklist",{items:["The broker is licensed, and I confirmed the licence number on the regulator's own website (not through a link on the broker's page).","In Uganda I can ask the Capital Markets Authority whether a firm is licensed to deal.","Spreads, commission and overnight swap are published clearly.","Withdrawal rules, fees and times are written down.","They offer a demo account and a trading platform I can try for free.","Nobody, not even support, has ever asked for my password."],rule:"A broker that fails any of these is not ready for your money."},"Interactive broker checklist"],
["h","What to compare"],
["table",["Item","Why it matters"],[["Regulation","The only real protection. Offshore &ldquo;registrations&rdquo; with no regulator are a warning."],["Spread and commission","They are your cost on every trade."],["Swap fees","Matter if you hold overnight."],["Withdrawals","Make a small one early to prove they pay out."],["Platform","MetaTrader 4 or 5 and cTrader are the common ones."]]],
["ex","A website advertises a &ldquo;bonus of 100% on your first deposit&rdquo; and a &ldquo;personal account manager&rdquo;. You look up the company on the regulator's register and find nothing. That is your answer. A real licence is checked in two minutes and is worth more than any bonus."],
["mist",["Trusting a licence number printed on the broker's own site without checking it independently.","Depositing a large amount first.","Sharing your login with a manager who &ldquo;trades for you&rdquo;."]],
["key",["Verify the licence directly with the regulator.","Compare spreads, commission, swaps and withdrawal terms.","Start small and test a withdrawal early.","Never give anyone your password."]]]});

L(10,{lead:"A candlestick is a tiny picture of a battle between buyers and sellers during one period. Learn to read one candle, and you can read any chart.",blocks:[
["fig","candleAnatomy",{},"Anatomy of a candle"],
["h","What one candle tells you"],
["p","Each candle shows four prices for its period (1 minute, 1 hour, 1 day and so on): the <b>open</b>, <b>high</b>, <b>low</b> and <b>close</b>. The thick <b>body</b> runs from open to close. The thin <b>wicks</b> (shadows) show how far price travelled and then retreated. A green candle (close above open) means buyers won that period; a red one means sellers won. Colours can differ between platforms, so check yours."],
["list",["<b>Long body</b>: one side dominated.","<b>Long wick</b>: price was pushed away from that level (rejection).","<b>Small body</b>: neither side won (indecision)."]],
["h","Three patterns to start with"],
["tabs",["p_doji","p_hammer","p_bullEng"]],
["note","Patterns need <b>context</b>. A hammer at a strong support level after a fall means something. The same shape in the middle of nowhere means almost nothing. Wait for the candle to close, and wait for confirmation. Many patterns fail."],
["ex","On the daily chart a long downtrend reaches a support level. A candle opens, drops 40 pips, then closes near its high, leaving a long lower wick. That is a hammer: sellers pushed hard and were rejected. You do not buy yet. You wait for the next candle to close higher, then place a buy with the stop just below the hammer's low."],
["mist",["Trading every pattern you see without checking where it appears.","Acting before the candle closes. The shape can change until the last second.","Ignoring the trend."]],
["key",["Each candle shows open, high, low and close.","The body shows who won; the wicks show rejection.","Doji = indecision, hammer = rejection of lows, engulfing = a takeover.","Context and confirmation matter more than the shape."]]]});

L(11,{lead:"A trend is the general direction of price. Knowing whether the market is climbing, falling or moving sideways is the first decision before every trade.",blocks:[
["tabs",["trend_up","trend_down","trend_range"]],
["h","How to read a trend"],
["p","Look at the swing points, the peaks and the troughs. <b>Uptrend</b>: each peak and each trough is higher than the last. <b>Downtrend</b>: each peak and trough is lower. <b>Range</b>: price bounces between two levels with no direction. A trend is considered intact until the pattern breaks, for example the first lower low in an uptrend."],
["h","Why it matters"],
["p","Trading with the trend gives your trades the wind at your back. Trading against it feels clever but is usually a fight with stronger players. A common rule: only buy in an uptrend, only sell in a downtrend, and when the market is ranging either trade the edges or wait."],
["p","Trends depend on the time frame. A pair can be rising on the daily chart while falling on the 5 minute chart. Always decide which chart you are trading (lesson 20)."],
["ex","EUR/USD on the daily chart made lows at 1.0800, 1.0870 and 1.0940 and highs at 1.1000, 1.1080 and 1.1160. That is an uptrend. You would look for buys after pullbacks and ignore sell signals on the 15 minute chart."],
["mist",["Calling a trend after only two points.","Trying to sell every new high because it &ldquo;must be too high&rdquo;.","Trading breakouts in the middle of a choppy range."]],
["key",["Higher highs and higher lows = uptrend; the reverse = downtrend.","Equal highs and lows = range.","Trade with the trend whenever you can."]]]});

L(12,{lead:"Prices tend to turn at the same places again and again. These levels are drawn from the past, and they are some of the most useful tools you have.",blocks:[
["clip","sr"],
["h","What they are"],
["p","<b>Support</b> is a price area where falls have often stopped because buyers appeared. <b>Resistance</b> is where rises have often stopped because sellers appeared. The more often a level held, and the stronger the reaction, the more traders watch it."],
["h","Role reversal"],
["p","When price breaks through a level, the old level frequently changes role: a broken resistance becomes support, and a broken support becomes resistance. Traders watch the retest of the broken level for entries."],
["h","Zones, not lines"],
["p","Price rarely turns at an exact number. Draw a <b>zone</b> around the wicks and bodies that cluster. Round numbers (1.1000, 150.00) also attract orders."],
["ex","EUR/USD fell to 1.0800 three times in two months and bounced each time. On the fourth visit it closes below 1.0790, then rallies back to 1.0800 and drops again. The broken support became resistance. A sell with a stop above 1.0830 and a target at the next support makes sense, if the trend agrees."],
["mist",["Entering exactly at the line with a tiny stop. Use the zone.","Treating a level as unbreakable. Every level eventually breaks.","Drawing dozens of levels. Mark only the obvious ones on higher time frames."]],
["key",["Support: price tends to stop falling. Resistance: price tends to stop rising.","A broken level often swaps roles.","Draw zones and prefer levels on the daily and 4 hour charts."]]]});

L(13,{lead:"Traders see repeated shapes in price because crowds behave in similar ways. Some shapes warn of a turn; others suggest the trend will carry on.",blocks:[
["h","Reversal patterns: the trend may end"],
["tabs",["hs","dtop","dbot"]],
["h","Continuation patterns: the trend may resume"],
["tabs",["flag","tri"]],
["h","How to trade them sensibly"],
["steps",[["1","Find the pattern at a level","A pattern in the middle of nowhere is weaker than one at support or resistance."],["2","Wait for confirmation","Do not trade the shape; trade the break. A close beyond the neckline, flag edge or triangle line."],["3","Set the stop on the other side","Beyond the head, the second top, the flag or the triangle."],["4","Measure a target","Many use the pattern's height projected from the breakout, then take profit or trail."]]],
["mist",["Trading a pattern before it breaks. Half of all &ldquo;double tops&rdquo; keep rising.","Ignoring false breakouts. Price pokes out, then returns inside: wait for a close.","Seeing shapes everywhere. If you must squint, there is no pattern."]],
["key",["Reversals: head and shoulders, double top, double bottom.","Continuations: flags, pennants, triangles.","Wait for the break, then confirm. False breakouts are common."]]]});

L(14,{lead:"A moving average smooths out the noise and shows the direction of the trend. It lags price on purpose, which is both its strength and its weakness.",blocks:[
["clip","ma"],
["h","Two kinds"],
["p","A <b>simple moving average (SMA)</b> is the plain average of the last N closing prices. A 5 period SMA of the closes 10, 12, 11, 13, 14 is (10+12+11+13+14) &divide; 5 = 12. An <b>exponential moving average (EMA)</b> gives more weight to recent prices, so it reacts faster."],
["table",["Period","Typical use"],[["20","Short term trend; pullbacks in active trends"],["50","Medium trend; common bounce area on the 4 hour and daily"],["200","Long term trend. Above it = long term uptrend, below = downtrend"]]],
["h","How traders use them"],
["list",["<b>Trend filter</b>: price above the 200 = look for buys only.","<b>Dynamic support</b>: pullbacks to the 20 or 50 in a trend.","<b>Crossovers</b>: a fast average crossing the slow one. Useful in a trend, bad in a range, because the signals are late and often wrong."]],
["ex","EUR/USD trades above its 200 EMA and the 20 EMA is above the 50 EMA. Price pulls back to the 20 EMA and prints a bullish engulfing candle. You buy with the stop below the pullback low. The moving averages did not predict anything; they only told you which side to be on."],
["mist",["Expecting a crossover to be an early signal. It confirms what already happened.","Using crossovers in sideways markets, where they whipsaw you repeatedly.","Adding six different averages."]],
["key",["SMA = plain average; EMA = weights recent prices more.","Common periods: 20, 50, 200.","They lag. Use them to see direction, not to predict turns."]]]});

L(15,{lead:"Indicators are calculations drawn from price. They do not see the future, but they make momentum, volatility and trend strength easier to see.",blocks:[
["tabs",["rsi","macd","bb","atr"]],
["h","Quick reference"],
["table",["Indicator","Measures","Useful for","Careful"],[["RSI (14)","Momentum, 0 to 100","Spotting stretched moves, divergence","Can stay above 70 for a long time in a trend"],["MACD","Momentum from two averages","Trend direction and momentum fading","Lags, whipsaws in ranges"],["Bollinger Bands","Volatility around an average","Squeezes and breakouts","A touch is not a signal"],["ATR (14)","Average candle size","Placing stops, sizing trades","Says nothing about direction"]]],
["note","Indicators are made from price, so stacking five of them mostly repeats the same information. Choose one for trend (a moving average), one for momentum (RSI or MACD) and one for volatility (ATR). Price and levels come first."],
["ex","ATR (14) on EUR/USD H1 is 12 pips. A stop 1.5 x ATR away is 18 pips. If your account risks $50 per trade, lots = 50 &divide; (18 &times; $10) = 0.27. When ATR doubles during news, the same formula automatically makes the position smaller."],
["mist",["Selling because RSI is over 70 in a strong uptrend.","Using the default settings blindly on every pair and time frame.","Trading indicator crossovers without checking the trend or levels."]],
["key",["RSI: above 70 &ldquo;overbought&rdquo;, below 30 &ldquo;oversold&rdquo;. These are alerts, not commands.","MACD shows momentum from two averages; Bollinger shows volatility; ATR shows typical movement.","Use few indicators and understand each."]]]});

L(16,{lead:"Fibonacci retracements estimate how far a pullback might go before the main move continues. The levels work because many traders watch them, so use them with other evidence.",blocks:[
["clip","fib"],
["h","How to draw it"],
["steps",[["1","Find a clear swing","In an uptrend choose a swing low and the swing high that followed it."],["2","Drag the tool low to high","In a downtrend you drag from high to low. The platform draws the levels."],["3","Watch the key levels","23.6, 38.2, 50, 61.8 and 78.6 percent. Many traders focus on 38.2 to 61.8 for pullback entries."],["4","Look for confluence","A level that also matches a support zone, a moving average or a round number is stronger."]]],
["ex","EUR/USD climbs from 1.0800 to 1.0900, a 100 pip swing. The 61.8% retracement is 100 &times; 0.618 = 61.8 pips below the top, at 1.0838. Price dips to 1.0840, which also sits on an old support, and prints a bullish engulfing candle. Three things agree. You buy with the stop under 1.0820 and a first target at the high."],
["mist",["Choosing the swing points after the fact to make the levels fit.","Trading a level alone. It is a map, not a signal.","Moving the lines around until something &ldquo;works&rdquo;."]],
["key",["Retracement levels: 38.2, 50 and 61.8 percent are the most watched.","Extensions (127.2, 161.8) can mark targets.","Use confluence with other levels and always use a stop."]]]});
