/* Lessons 49-56 and a few extra widgets */
NX.W.pivots=function(h){
  var out=H2("div","out"),box=H2("div","chartbox");
  function H2(t,c){return NX.H(t,c);}
  var hi=NX.S(h,"Yesterday's high",1.1,1.12,0.0005,1.108,function(v){return v.toFixed(4);},up);
  var lo=NX.S(h,"Yesterday's low",1.08,1.1,0.0005,1.0985,function(v){return v.toFixed(4);},up);
  var cl=NX.S(h,"Yesterday's close",1.08,1.12,0.0005,1.104,function(v){return v.toFixed(4);},up);
  h.appendChild(box);h.appendChild(out);
  function up(){
    var H_=+hi.value,L_=+lo.value,C_=+cl.value;if(L_>H_){var t=L_;L_=H_;H_=t;}
    var P=(H_+L_+C_)/3,R1=2*P-L_,S1=2*P-H_,R2=P+(H_-L_),S2=P-(H_-L_);
    var lv=[["R2",R2,NX.K.dn],["R1",R1,NX.K.warn],["P",P,NX.K.blue],["S1",S1,NX.K.acc],["S2",S2,NX.K.acc]];
    var mx=R2+0.0008,mn=S2-0.0008,W2=760,Ht=230;function Y(v){return 10+(mx-v)/(mx-mn)*(Ht-20);}
    var s='<svg viewBox="0 0 '+W2+' '+Ht+'" xmlns="http://www.w3.org/2000/svg">';
    lv.forEach(function(l){s+='<line x1="80" x2="700" y1="'+Y(l[1])+'" y2="'+Y(l[1])+'" stroke="'+l[2]+'" stroke-width="2" stroke-dasharray="'+(l[0]==="P"?"":"6 4")+'"/>'+NX.txt(74,Y(l[1])+4,l[0],l[2],"end",13,700)+NX.txt(706,Y(l[1])+4,l[1].toFixed(4),NX.K.fg,"start",12,500);});
    s+='<rect x="380" y="'+Y(H_)+'" width="30" height="'+(Y(L_)-Y(H_))+'" fill="'+NX.K.mut+'" fill-opacity=".3"/>'+NX.txt(395,Y(H_)-4,"yesterday",NX.K.mut,"middle",10,500);
    box.innerHTML=s+'</svg>';
    out.innerHTML='<p>P = (H + L + C) &divide; 3 = <b>'+P.toFixed(4)+'</b>. Price often reacts at P, R1 and S1; intraday traders use them as targets.</p>';
  }
  up();
};

L(49,{lead:"A reference of the most common candlestick patterns. Each demo shows the setup, the pattern and what happened next. Remember: patterns matter only at important levels and with the trend.",blocks:[
["h","Single candles"],
["tabs",["p_doji","p_hammer","p_hanging","p_shooting","p_invhammer","p_marubozu","p_spinning"]],
["h","Two candles"],
["tabs",["p_bullEng","p_bearEng","p_harami","p_piercing","p_tweezer"]],
["h","Three candles"],
["tabs",["p_morning","p_evening","p_soldiers","p_crows"]],
["note","Dark cloud cover is the mirror of the piercing line: after a rise, a red candle opens above the previous high and closes below its midpoint. Wicks show rejection, bodies show who won the period. Wait for the candle to close."],
["key",["Bodies show who won; wicks show rejection.","Reversal shapes need a trend before them and a level around them.","One pattern is never enough on its own."]]]});

L(50,{lead:"Fibonacci levels and pivot points work because many traders draw the same lines. The more of them agree at one price, the more likely price reacts.",blocks:[
["clip","fib"],
["cards",[["Retracements","23.6, 38.2, 50, 61.8, 78.6 percent. Many focus on 38.2 to 61.8 for pullback entries."],["Extensions (targets)","127.2 and 161.8 percent of the previous swing."],["Confluence","A level that also matches support, a moving average or a round number is stronger."]]],
["h","Pivot points"],
["p","From yesterday's high (H), low (L) and close (C): <b>P = (H + L + C) &divide; 3</b>, R1 = 2P &minus; L, S1 = 2P &minus; H, R2 = P + (H &minus; L), S2 = P &minus; (H &minus; L)."],
["fig","pivots",{},"Pivot calculator"],
["p","Round numbers (1.1000, 150.00, 4,000 on gold) also act as magnets. None of this is magic: always use a stop."],
["ex","Yesterday EUR/USD: high 1.1080, low 1.0985, close 1.1040. P = 1.1035. R1 = 1.1085, S1 = 1.0990. Today price rallies and stalls at R1, where a 61.8% retracement and a round number also sit. Three reasons to take profit or sell."],
["key",["Fibonacci: draw low to high in an uptrend; watch 38.2 to 61.8.","Pivots: P, R1, S1 are the most watched.","Confluence beats a lone level."]]]});

L(51,{lead:"Big traders need liquidity, which means they need other people's orders to trade against. These concepts try to describe where those orders sit and how price moves between them.",blocks:[
["tabs",["bos","choch","sweep","fvg"]],
["cards",[["Liquidity sweep","Price runs to the stops above highs or below lows and then reverses."],["BOS / CHoCH","Break of structure continues the trend; change of character warns of a reversal."],["Fair value gap","A fast move leaves a gap that price often revisits."],["Order block","The last opposite candle before a strong move, treated as a zone where orders remain."],["Premium / discount","Sell in the upper half of a range, buy in the lower half."]]],
["note","Many of these ideas are <b>subjective and not proven</b>. Define each with exact rules, test them on charts, and keep your stop outside obvious liquidity."],
["key",["Stops cluster above highs and below lows.","Test every concept; do not take it on trust.","Place stops beyond the obvious level, not right at it."]]]});

L(52,{lead:"A quick reference for which pairs move together, which move apart, and what to do about it.",blocks:[
["fig","corr",{},"What correlation looks like"],
["table",["Moves together (+)","Moves opposite (&minus;)"],[["EUR/USD and GBP/USD","EUR/USD and USD/CHF (strong)"],["AUD/USD and NZD/USD","EUR/USD and the US dollar index"],["AUD/USD and gold","Gold and the US dollar"],["AUD/JPY and stock indices","USD/CAD and oil"],["USD/JPY and US 10-year yields",""]]],
["list",["Buying EUR/USD and GBP/USD together is mostly one bet on USD weakness, so your real risk is double.","Buying EUR/USD and USD/CHF is a hedge that nearly cancels out.","Correlations change over time. Check on D1 charts for the last 3 to 6 months."]],
["note","Rule: treat strongly correlated trades as <b>one position</b> and split the risk between them."],
["key",["Correlated trades multiply risk.","Check correlation before opening a second trade.","Split the risk when pairs are related."]]]});

L(53,{lead:"Five small formulas decide whether a trader survives. Learn them until they feel obvious.",blocks:[
["h","1. Recovery from a loss"],
["fig","ddCurve",{}],
["h","2. Break-even win rate"],
["fig","rrWin",{}],
["p","<b>Win rate needed = 1 &divide; (1 + reward-to-risk)</b>, before costs. 1:1 needs 50%, 1:2 needs 33.3%, 1:3 needs 25%."],
["h","3. Expectancy"],
["fig","equitySim",{}],
["p","<b>Expectancy = win rate &times; average win &minus; loss rate &times; average loss</b>. Example: 40% wins of 2R and 60% losses of 1R = +0.2R per trade."],
["h","4. Losing streaks happen"],
["p","With a 50% win rate, seven losses in a row will occur sometimes. At 1% risk you lose about 7%. At 10% risk you lose most of the account."],
["h","5. Rules that protect you"],
["list",["Risk 0.5% to 1% per trade.","Cap total open risk, for example at 3%.","Daily loss limit, for example 2%. Stop for the day when you hit it."]],
["key",["The deeper the loss, the harder the recovery.","Break-even win rate = 1 &divide; (1 + ratio).","Small risk is what lets you survive losing streaks."]]]});

L(54,{lead:"Professionals do the same short checks before every session and every trade. A checklist is boring, and it prevents the mistakes that boredom and excitement cause.",blocks:[
["h","Before the session"],
["list",["Check the economic calendar and news.","Mark higher time frame levels (D1, H4) and note the trend.","Decide which pairs you will trade today."]],
["h","Before every trade"],
["fig","checklist",{items:["Does it match my written strategy?","Is the higher time frame trend aligned?","Is the stop at a logical level, and is the reward at least 1.5 to 2 times the risk?","Is risk 1% or less, and total open risk within my limit?","Is the spread normal and no major news in the next 30 minutes?","Am I calm and rested, not chasing a loss?"],rule:"All must be yes."},"The pre-trade checklist"],
["h","After the trade and every week"],
["list",["Screenshot the entry and exit. Record pair, reason, risk, result and emotion in your journal.","Weekly: review all trades, count rule breaks, find your best pair, session and setup, and cut what loses."]],
["key",["Check the calendar first.","Answer six questions before clicking.","Journal every trade and review every week."]]]});

L(55,{lead:"Becoming consistent takes time. Most retail traders lose money, so plan for years rather than weeks, and measure progress by process, not by profit.",blocks:[
["steps",[["M1-2","Foundations","Lessons 1 to 9: pips, lots, leverage and order types. Open a demo account."],["M3-4","Charts","Candlesticks, trends, support and resistance. Mark levels daily."],["M5-6","Tools and risk","Indicators, Fibonacci, risk management. Choose one pair and one time frame."],["M7-8","Your strategy","Write one complete strategy and backtest at least 100 trades."],["M9-10","Forward test","Trade it on demo with a journal. Track expectancy and drawdown."],["M11","Expand","Add a second pair or gold only if the first is profitable."],["M12","Go live small","Only if the demo results are consistent for 3 months or more. Smallest size, strict risk."]]],
["fig","diagram",{type:"chain",items:["Learn","Demo","Backtest","Forward test","Live, tiny size"]},"The path"],
["h","Habits of experts"],
["list",["Protect capital first.","Follow the rules.","Review every week and accept losses.","Never risk money you cannot afford to lose."]],
["note","This is education, not financial advice, and no strategy guarantees profit."],
["key",["Plan for 12 months of learning.","Demo, then tiny live size.","Process first, profit later."]]]});

L(56,{lead:"All the words you will meet in one searchable list.",blocks:[
["fig","glossary",{terms:[["Ask","Price to buy."],["Bid","Price to sell."],["Base","First currency in a pair."],["Quote","Second currency in a pair."],["Pip","Standard smallest price step (0.0001, or 0.01 for JPY)."],["Pipette","A tenth of a pip."],["Lot","100,000 units. Mini 10,000, micro 1,000."],["Leverage","Borrowed exposure."],["Margin","Deposit needed to open a trade."],["Long","Buy."],["Short","Sell."],["Stop loss","Closes a losing trade."],["Take profit","Closes a winning trade."],["Trailing stop","A stop that follows price."],["Slippage","Fill at a different price than requested."],["Gap","A price jump between candles."],["Swap","Overnight financing."],["Rollover","The daily time swap is applied."],["Drawdown","Fall from a peak in equity."],["Hedge","A position that offsets another."],["Scalping","Very short trades."],["Day trading","Closes before the day ends."],["Swing trading","Days to weeks."],["Volatility","Size of price swings."],["ATR","Average true range."],["Risk-on / risk-off","Investor mood."],["Spread","Ask minus bid."],["Commission","A fee charged per lot."],["DXY","US dollar index."],["NFP","Non-Farm Payrolls, the US jobs report."],["CPI","Consumer Price Index, a measure of inflation."],["FOMC","The Fed's rate-setting committee."],["ECN","Electronic communication network broker."],["CFD","Contract for difference: a way to trade price without owning the asset."],["Equity","Balance plus floating profit or loss."],["Margin call","Warning that margin level is low."],["Stop out","Trades closed automatically by the broker."],["R","The amount you risk on a trade, used as a unit of result."]]},"Search the glossary"],
["key",["Learn a few terms a day.","If a word is unclear, look it up here."]]]});
