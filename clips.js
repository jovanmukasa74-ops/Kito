/* Nector lesson viewer: all animated demonstration clips. Prices are made up (pips from 1.1000). */
(function(){
"use strict";
var NX=window.NX,K=NX.K,C=NX.clips,walk=NX.walk,ohlc=NX.ohlc;
function reg(name,tab,title,cs,anns,steps,intro,extra){var o={tab:tab,title:title,candles:cs,anns:anns||[],steps:steps||[],intro:intro||""};if(extra)for(var k in extra)o[k]=extra[k];C[name]=o;return o;}
function idx(kp){var s=-1,o=[];kp.forEach(function(p,i){s+=i?p[1]:1;o.push(s);});return o;}   // bar index of each key point
function swing(kp,i,lab,col,lo){var ix=idx(kp);return{k:"dot",x:ix[i],y:kp[i][0],c:col,label:lab,dy:lo?16:-8,at:ix[i]+0.8};}
function crossAnns(cs,f,s,at0){var cl=cs.map(function(c){return c[3];}),a=f(cl),b=s(cl),o=[];
  for(var i=1;i<cl.length;i++){if(a[i]==null||b[i]==null||a[i-1]==null||b[i-1]==null)continue;
    var up=a[i-1]<=b[i-1]&&a[i]>b[i],dn=a[i-1]>=b[i-1]&&a[i]<b[i];
    if(up)o.push({k:"arrow",x:i,y:a[i],dir:"up",c:K.acc,label:"bullish cross",at:i});
    if(dn)o.push({k:"arrow",x:i,y:a[i],dir:"down",c:K.dn,label:"bearish cross",at:i});}
  return o;}

/* ---------------- pattern builder (candlestick lessons) ---------------- */
function pat(name,o){
  var dn=o.dir==="down",seed=o.seed||5;
  var lead=walk([[0,0],[dn?-42:42,8]],3.5,seed),base=lead[lead.length-1][3];
  var pcs=o.pc.map(function(c){return c.map(function(v){return v+base;});}),last=pcs[pcs.length-1][3];
  var f=walk([[last,0],[last+(o.after==="up"?30:-30),4]],3,seed+3);
  var cs=lead.concat(pcs,f),a=lead.length,b=a+pcs.length-1,mn=1e9,mx=-1e9;
  pcs.forEach(function(c){mn=Math.min(mn,c[2]);mx=Math.max(mx,c[1]);});
  var anns=[{k:"box",x1:a,x2:b,y1:mn-3,y2:mx+3,c:K.warn,label:o.label||o.title,at:b+0.6},
            {k:"arrow",x:b+2,y:cs[b+2][3]+(o.after==="up"?-5:5),dir:o.after==="up"?"up":"down",c:o.after==="up"?K.acc:K.dn,label:o.after==="up"?"price rises":"price falls",at:b+2.4}];
  reg(name,o.tab,o.title,cs,anns,[{at:a,say:o.say[1]},{at:b+1,say:o.say[2],hold:2200}],o.say[0]);
}
var shapes={
 doji:{tab:"Doji",title:"Doji: indecision",dir:"up",pc:[[0,9,-9,0.4]],after:"down",label:"DOJI",say:["The market has been climbing. Buyers are in control.","A doji: it opened and closed at almost the same price. Both sides pushed and neither won.","After a long run, indecision can mean the move is tiring. Here sellers take over. It is a warning, not a promise."]},
 hammer:{tab:"Hammer",title:"Hammer: rejection of lower prices",dir:"down",pc:[[0,1.5,-17,1]],after:"up",label:"HAMMER",say:["A falling market. Sellers have pushed price down for 8 candles.","A hammer: price dropped hard, then buyers pushed it all the way back up. The long lower wick shows rejection of low prices.","Buyers defended the low and price recovered. Confirm with the next candle before trusting it."]},
 hanging:{tab:"Hanging man",title:"Hanging man: same shape, opposite place",dir:"up",pc:[[0,1.5,-17,1]],after:"down",label:"HANGING MAN",say:["A rising market.","Same shape as a hammer but after a rise. Sellers pushed price down hard during the candle, though buyers recovered it.","It hints that sellers are appearing. Wait for a confirming bearish candle."]},
 shooting:{tab:"Shooting star",title:"Shooting star: rejection of higher prices",dir:"up",pc:[[0,17,-1.5,-1.5]],after:"down",label:"SHOOTING STAR",say:["A rising market.","Price shot up but was pushed back down by the close. The long upper wick shows rejection of the highs.","Buyers failed to hold the top. Confirmation helps: a close below the star's low."]},
 invhammer:{tab:"Inverted hammer",title:"Inverted hammer",dir:"down",pc:[[-1,16,-2,0.5]],after:"up",label:"INVERTED HAMMER",say:["A falling market.","A long upper wick after a fall: buyers tried to lift price. They did not hold the top, but they showed up.","The next candle matters. A strong green candle confirms the buyers."]},
 marubozu:{tab:"Marubozu",title:"Marubozu: a candle with no wicks",dir:"up",pc:[[0,21,-0.5,20.5]],after:"up",label:"MARUBOZU",say:["A mild uptrend.","A marubozu: a big body with almost no wicks. It opened near the low and closed near the high.","One side controlled the whole period. It often shows strong momentum."]},
 spinning:{tab:"Spinning top",title:"Spinning top",dir:"up",pc:[[-2,11,-11,2]],after:"down",label:"SPINNING TOP",say:["An uptrend.","A small body with wicks on both sides: price moved a lot but ended close to where it began.","Like the doji, it shows indecision. It needs context."]},
 bullEng:{tab:"Bullish engulfing",title:"Bullish engulfing",dir:"down",pc:[[0,1,-10,-9],[-11,4,-12,3]],after:"up",label:"BULLISH ENGULFING",say:["A downtrend. Sellers lead.","A small red candle, then a green body that covers the whole previous body. Buyers have taken over in one candle.","The bigger the engulfing candle and the stronger the level it forms at, the better."]},
 bearEng:{tab:"Bearish engulfing",title:"Bearish engulfing",dir:"up",pc:[[0,10,-1,9],[11,12,-4,-3]],after:"down",label:"BEARISH ENGULFING",say:["An uptrend. Buyers lead.","A small green candle, then a red body that covers it completely. Sellers have taken over.","Most reliable at a resistance level or after a long rise."]},
 harami:{tab:"Harami",title:"Harami: a pause inside the previous body",dir:"down",pc:[[0,1,-27,-26],[-19,-12,-21,-14]],after:"up",label:"HARAMI",say:["A downtrend with a large red candle.","The next candle is small and sits inside the body of the big one. The sellers' push ran out of energy.","A harami is a pause, not a reversal. It needs confirmation."]},
 piercing:{tab:"Piercing line",title:"Piercing line",dir:"down",pc:[[0,1,-23,-22],[-26,-9,-27,-8]],after:"up",label:"PIERCING LINE",say:["A downtrend with a strong red candle.","The next candle opens lower, then closes above the midpoint of the red candle. Buyers fought back hard.","Closing beyond the middle is what makes it count."]},
 tweezer:{tab:"Tweezer bottom",title:"Tweezer bottom: two equal lows",dir:"down",pc:[[0,1,-19,-15],[-15,-2,-19,-3]],after:"up",label:"TWEEZER BOTTOM",say:["A downtrend.","Two candles reach exactly the same low. Price tried to go lower twice and was rejected both times.","A tweezer bottom marks a level the sellers could not break."]},
 morning:{tab:"Morning star",title:"Morning star (3 candles)",dir:"down",pc:[[0,1,-25,-24],[-28,-26,-31,-27],[-26,4,-27,1]],after:"up",label:"MORNING STAR",say:["A downtrend. A big red candle shows the sellers' power.","A small candle gaps lower: the selling slows. Then a strong green candle closes high up inside the first candle.","The mood has flipped from sellers to buyers. A classic bottom reversal."]},
 evening:{tab:"Evening star",title:"Evening star (3 candles)",dir:"up",pc:[[0,25,-1,24],[28,31,26,27],[26,27,-4,-1]],after:"down",label:"EVENING STAR",say:["An uptrend. A big green candle shows the buyers' power.","A small candle on top: the buying slows. Then a strong red candle closes deep inside the first.","The mood has flipped from buyers to sellers. A classic top reversal."]},
 soldiers:{tab:"Three white soldiers",title:"Three white soldiers",dir:"down",pc:[[0,11,-1,10],[9,21,8,20],[19,31,18,30]],after:"up",label:"THREE WHITE SOLDIERS",say:["A downtrend, then a pause.","Three strong green candles in a row, each closing higher than the one before.","Buyers are in firm control. If it comes after a big rise it can be exhaustion, so check the level."]},
 crows:{tab:"Three black crows",title:"Three black crows",dir:"up",pc:[[0,1,-11,-10],[-9,-8,-21,-20],[-19,-18,-31,-30]],after:"down",label:"THREE BLACK CROWS",say:["An uptrend, then a pause.","Three strong red candles in a row, each closing lower than the last.","Sellers are in firm control."]}
};
for(var n in shapes)pat("p_"+n,shapes[n]);
C.p_doji.title=shapes.doji.title;

/* ---------------- trends ---------------- */
(function(){
  var kp=[[0,0],[30,6],[12,4],[48,6],[28,4],[70,7]],ix=idx(kp),cs=walk(kp,3.2,3);
  reg("trend_up","Uptrend","Uptrend: higher highs and higher lows",cs,[
    {k:"dot",x:ix[1],y:30,c:K.acc,label:"high 1",at:ix[1]},{k:"dot",x:ix[3],y:48,c:K.acc,label:"HIGHER high",at:ix[3]},{k:"dot",x:ix[5],y:70,c:K.acc,label:"HIGHER high",at:ix[5]},
    {k:"dot",x:ix[2],y:12,c:K.blue,label:"low 1",dy:16,at:ix[2]},{k:"dot",x:ix[4],y:28,c:K.blue,label:"HIGHER low",dy:16,at:ix[4]},
    {k:"path",pts:[[ix[2],12],[ix[4],28]],c:K.blue,at:ix[4]}],
    [{at:ix[1],say:"Price makes a first peak. Then it pulls back."},{at:ix[2],say:"The pullback stops at a low. Watch: will the next low be lower or higher?"},{at:ix[3],say:"A higher high. Buyers pushed beyond the last peak."},{at:ix[4],say:"A higher low. Sellers could not push as far this time. That staircase is an uptrend."},{at:ix[5]+1,say:"As long as the higher lows hold, the trend is intact. Buy pullbacks, not breakouts of the unknown."}],"An uptrend is a staircase going up.");
  var kd=[[70,0],[40,6],[58,4],[22,6],[40,4],[0,7]],id=idx(kd),cd=walk(kd,3.2,8);
  reg("trend_down","Downtrend","Downtrend: lower highs and lower lows",cd,[
    {k:"dot",x:id[2],y:58,c:K.dn,label:"lower high",at:id[2]},{k:"dot",x:id[4],y:40,c:K.dn,label:"LOWER high",at:id[4]},
    {k:"dot",x:id[1],y:40,c:K.blue,label:"low",dy:16,at:id[1]},{k:"dot",x:id[3],y:22,c:K.blue,label:"LOWER low",dy:16,at:id[3]},{k:"dot",x:id[5],y:0,c:K.blue,label:"LOWER low",dy:16,at:id[5]}],
    [{at:id[1],say:"Price falls to a first low, then bounces."},{at:id[2],say:"The bounce fails below the previous high: a lower high."},{at:id[3],say:"Then a lower low. Sellers keep winning."},{at:id[5]+1,say:"Lower highs and lower lows: a downtrend. Sell rallies that fail, rather than buying because it looks cheap."}],"A downtrend is a staircase going down.");
  var kr=[[20,0],[60,6],[20,6],[60,6],[20,6],[60,6],[20,6]],ir=idx(kr),cr=walk(kr,3,12);
  reg("trend_range","Range","Range: sideways movement",cr,[
    {k:"zone",y1:55,y2:66,c:K.dn,label:"top of range (sellers appear)",at:6},{k:"zone",y1:14,y2:25,c:K.acc,label:"bottom of range (buyers appear)",at:6}],
    [{at:6,say:"Price rises, stalls near the same level and falls back."},{at:20,say:"It bounces between two zones again and again. No higher highs, no lower lows: a range."},{at:34,say:"Range markets can be traded from the edges, but they end in a breakout. Trend traders simply wait."}],"Neither side is winning.");
})();

/* ---------------- support and resistance ---------------- */
(function(){
  var kp=[[0,0],[58,7],[20,6],[60,6],[22,6],[59,5],[98,7],[63,5],[110,6]],cs=walk(kp,3,14),ix=idx(kp);
  reg("sr","Support & resistance","Support, resistance and the role change",cs,[
    {k:"zone",y1:55,y2:66,c:K.dn,label:"RESISTANCE zone",at:ix[1],until:ix[6]-1},
    {k:"zone",y1:16,y2:26,c:K.acc,label:"SUPPORT zone",at:ix[2],x2:ix[5]},
    {k:"zone",y1:55,y2:66,c:K.acc,label:"old resistance becomes SUPPORT",x1:ix[6],at:ix[6]+0.3},
    {k:"dot",x:ix[7],y:63,c:K.acc,label:"retest holds",la:"l",at:ix[7]}],
    [{at:ix[1],say:"Price rises and stops near 1.1058. Sellers appeared there."},{at:ix[2],say:"It falls to a low where buyers step in: support."},{at:ix[3],say:"Back to the same top. A level that has stopped price twice is a strong one."},{at:ix[5],say:"A third touch. The more times a level is tested, the weaker it tends to get."},{at:ix[6],say:"Price breaks above! Old resistance often turns into new support."},{at:ix[8]+1,say:"Price comes back to retest the broken level and bounces. Role reversal. Treat levels as zones, not exact lines."}],"Price remembers levels where it turned before.");
})();

/* ---------------- chart patterns ---------------- */
(function(){
  var kp=[[0,0],[40,8],[22,5],[62,8],[22,5],[42,7],[-6,10]],ix=idx(kp),cs=walk(kp,2.6,2);
  reg("hs","Head & shoulders","Head and shoulders (reversal)",cs,[
    {k:"dot",x:ix[1],y:40,c:K.warn,label:"left shoulder",at:ix[1]},{k:"dot",x:ix[3],y:62,c:K.warn,label:"head",at:ix[3]},{k:"dot",x:ix[5],y:42,c:K.warn,label:"right shoulder",at:ix[5]},
    {k:"hline",y:22,c:K.blue,label:"neckline",at:ix[4]},{k:"arrow",x:ix[6]-3,y:cs[ix[6]-3][3]-3,dir:"down",c:K.dn,label:"neckline broken: sell signal",at:ix[6]-3}],
    [{at:ix[1],say:"A rise and a pullback: the left shoulder."},{at:ix[3],say:"A higher peak: the head. Still an uptrend."},{at:ix[4],say:"Pullback to the same low as before. These two lows form the neckline."},{at:ix[5],say:"A lower peak: the right shoulder. Buyers could not even match the head."},{at:ix[6]-3,say:"Price breaks the neckline. Only now is the pattern confirmed. A common target: the head's height measured down from the neckline."}],"The shape of a tired uptrend.");
  var kd=[[0,0],[50,8],[25,6],[50,6],[-5,9]],id=idx(kd),cd=walk(kd,2.6,4);
  reg("dtop","Double top","Double top (reversal)",cd,[{k:"zone",y1:46,y2:56,c:K.dn,label:"two equal highs",at:id[3]},{k:"hline",y:25,c:K.blue,label:"neckline",at:id[2]},{k:"arrow",x:id[4]-2,y:cd[id[4]-2][3]-3,dir:"down",c:K.dn,label:"break = confirmation",at:id[4]-2}],
    [{at:id[1],say:"Price rises to a high, then pulls back to a low."},{at:id[3],say:"It rises again to the same high and fails. Buyers tried twice and were rejected."},{at:id[4]-2,say:"When price falls under the middle low (the neckline) the pattern is confirmed. Beware: many double tops are only pauses."}],"M-shaped: two failed attempts.");
  var kb=[[0,0],[-50,8],[-25,6],[-50,6],[5,9]],ib=idx(kb),cb=walk(kb,2.6,6);
  reg("dbot","Double bottom","Double bottom (reversal)",cb,[{k:"zone",y1:-56,y2:-46,c:K.acc,label:"two equal lows",at:ib[3]},{k:"hline",y:-25,c:K.blue,label:"neckline",at:ib[2]},{k:"arrow",x:ib[4]-2,y:cb[ib[4]-2][3]+3,dir:"up",c:K.acc,label:"break = confirmation",at:ib[4]-2}],
    [{at:ib[1],say:"Price falls to a low and bounces."},{at:ib[3],say:"It falls again to the same low and is rejected again: a W shape."},{at:ib[4]-2,say:"A close above the neckline confirms it. Stop below the lows."}],"W-shaped: two failed attempts to go lower.");
  var kf=[[0,0],[72,6],[54,9],[112,8]],ifl=idx(kf),cf=walk(kf,2.4,9);
  reg("flag","Flag","Bull flag (continuation)",cf,[{k:"box",x1:ifl[1]+1,x2:ifl[2],y1:50,y2:76,c:K.warn,label:"flag: a small, orderly pullback",at:ifl[2]},{k:"line",x1:0,y1:0,x2:ifl[1],y2:72,c:K.blue,label:"pole",la:"l",at:ifl[1]},{k:"arrow",x:ifl[2]+2,y:cf[ifl[2]+2][3]-4,dir:"up",c:K.acc,label:"breakout, trend resumes",at:ifl[2]+2}],
    [{at:ifl[1],say:"A sharp, strong rise: the pole."},{at:ifl[2],say:"Then a small, slow drift down in a tight channel: the flag. Traders take a rest."},{at:ifl[2]+2,say:"A break above the flag usually continues the original move. Stop below the flag, target about the length of the pole."}],"A pause in a strong move.");
  var kt=[[0,0],[50,6],[10,5],[42,5],[18,4],[36,4],[26,3],[75,7]],it=idx(kt),ct=walk(kt,1.8,15);
  reg("tri","Triangle","Symmetrical triangle (breakout)",ct,[{k:"line",x1:ix0(it,1),y1:50,x2:it[6]+1,y2:36,c:K.dn,dash:true,at:it[3]},{k:"line",x1:it[2],y1:10,x2:it[6]+1,y2:26,c:K.acc,dash:true,at:it[4]},{k:"arrow",x:it[7]-3,y:ct[it[7]-3][3]-4,dir:"up",c:K.acc,label:"breakout (could go either way)",at:it[7]-3}],
    [{at:it[3],say:"Highs get lower and lows get higher. Price is squeezing into a smaller space."},{at:it[6],say:"Volatility shrinks like a coiled spring. A breakout is coming, but which way?"},{at:it[7]-3,say:"Wait for a candle to close outside the triangle. Beware of false breakouts that return inside."}],"Compression before a decision.");
  function ix0(a,i){return a[i];}
})();

/* ---------------- moving averages ---------------- */
(function(){
  var kp=[[0,0],[70,22],[40,12],[105,22],[30,26]],cs=walk(kp,5,17);
  var anns=[{k:"ma",n:10,type:"ema",c:K.warn,label:"EMA 10 (fast)",at:10},{k:"ma",n:30,type:"sma",c:K.blue,label:"SMA 30 (slow)",at:30}].concat(crossAnns(cs,function(c){return NX.ema(c,10);},function(c){return NX.sma(c,30);}));
  reg("ma","Moving averages","Moving averages: smoothing and lag",cs,anns,
    [{at:10,say:"The orange line (exponential, period 10) follows recent prices closely. It reacts fast."},{at:30,say:"The blue line (simple, period 30) is the average of the last 30 closes. Smoother, but it reacts later."},{at:44,say:"In a trend, price stays on one side of the average. Pullbacks to it can be entries."},{at:70,say:"When the fast line crosses the slow one, the trend may be changing. But the lines lag: the move has often started already."}],"An average of recent closes, redrawn on every candle.");
})();

/* ---------------- indicators ---------------- */
(function(){
  var cs=walk([[0,0],[40,10],[120,16],[90,6],[40,12]],4,6);
  reg("rsi","RSI","RSI: momentum from 0 to 100",cs,[{k:"zone",y1:100,y2:125,c:K.dn,label:"price very stretched upward",x1:16,x2:26,at:20}],
    [{at:12,say:"RSI compares recent gains with recent losses on a 0 to 100 scale."},{at:22,say:"Above 70 is called overbought, below 30 oversold. These are warnings, not signals."},{at:30,say:"In a strong trend RSI can stay above 70 for a long time while price keeps rising. Selling just because RSI is above 70 is a classic mistake."},{at:36,say:"RSI is more useful when momentum fades while price still makes new highs (divergence), or to confirm a trend."}],"A 14-candle momentum gauge.",{sub:"rsi",H:340});
  var cm=walk([[0,0],[40,14],[40,10],[-20,18],[10,14]],3.6,4);
  reg("macd","MACD","MACD: momentum from two averages",cm,[],
    [{at:20,say:"MACD subtracts a slow average from a fast one. The blue line is that gap; orange is its own average (the signal)."},{at:34,say:"When blue crosses above orange, momentum is turning up. The bars show the gap between the two."},{at:50,say:"When bars shrink towards zero, momentum is fading even though price may still be rising."}],"The gap between two averages.",{sub:"macd",H:340});
  var cb=walk([[0,0],[4,14],[3,8],[3,6],[44,8],[40,6]],3,8);
  reg("bb","Bollinger","Bollinger Bands: volatility around an average",cb,[{k:"bb",n:20,m:2,c:K.pur,at:20}],
    [{at:22,say:"The middle line is a 20 period average. The outer bands sit 2 standard deviations away."},{at:30,say:"Narrow bands = quiet market (a squeeze). Volatility goes in cycles."},{at:40,say:"When price breaks out, bands widen. Touching a band is not a sell or buy signal by itself: in a strong trend price can ride the band."}],"Bands that breathe with volatility.");
  var ca=walk([[0,0],[1,16],[4,10],[2,6],[40,8],[10,10]],2,22);
  reg("atr","ATR","ATR: how far price usually moves",ca,[{k:"hline",y:-14,c:K.dn,label:"stop = entry - 1.5 x ATR",at:30}],
    [{at:12,say:"ATR is the average size of a candle's range (high to low) over 14 candles."},{at:24,say:"It rises when the market is wild and falls when it is quiet."},{at:34,say:"Use it for stop distance: a stop of 1.5 x ATR sits outside normal noise. In a wild market, the same stop in pips would be too tight."}],"Volatility measured in pips.",{sub:"atr",H:340});
})();

/* ---------------- Fibonacci ---------------- */
(function(){
  var kp=[[0,0],[100,16],[38,10],[135,16]],ix=idx(kp),cs=walk(kp,3,13);
  function L(r){return 100-r*100;}
  reg("fib","Fibonacci","Fibonacci retracement",cs,[
    {k:"line",x1:0,y1:0,x2:ix[1],y2:100,c:K.mut,dash:true,label:"1) pick swing low and swing high",at:ix[1]},
    {k:"hline",y:L(0.382),c:K.blue,label:"38.2%",at:ix[1]+0.5},{k:"hline",y:L(0.5),c:K.warn,label:"50%",at:ix[1]+0.7},{k:"hline",y:L(0.618),c:K.acc,label:"61.8%",at:ix[1]+0.9},
    {k:"dot",x:ix[2],y:38,c:K.acc,label:"bounce near 61.8%",dy:16,at:ix[2]},{k:"hline",y:127.2,c:K.pur,label:"127.2% extension (target)",at:ix[3]-3}],
    [{at:ix[1],say:"A strong rise from a swing low to a swing high. Now price starts to pull back."},{at:ix[1]+1,say:"Draw the levels: 38.2%, 50% and 61.8% of the rise. These show how deep a pullback may go."},{at:ix[2],say:"Price pulls back into the zone and buyers step in near 61.8%. A candle pattern here adds confirmation."},{at:ix[3]-3,say:"Extension levels (127.2%, 161.8%) beyond the old high are used as targets. Fibonacci works partly because many traders watch the same levels. Never trade it alone."}],"Where might a pullback end?");
})();

/* ---------------- news ---------------- */
(function(){
  var flat=walk([[0,0],[1,10],[1,12]],2.5,30),
      spike=ohlc("2,10,1,9;9,38,6,32;32,36,-14,-9;-9,5,-30,-24;-24,-18,-28,-20"),
      after=walk([[-20,0],[-34,8]],3,31),cs=flat.concat(spike,after);
  reg("news","News spike","What happens around a big news release",cs,[
    {k:"vline",x:12,c:K.warn,label:"NFP released",at:11.5},{k:"zone",y1:-4,y2:6,c:K.mut,label:"quiet before the news",x1:0,x2:11,at:0.5},
    {k:"text",x:15,y:42,text:"first spike up",c:K.acc,at:14},{k:"text",x:16,y:-35,text:"reverses within minutes",c:K.dn,at:16}],
    [{at:11,say:"Price is quiet. Spreads are normal. Many traders are waiting."},{at:12,say:"The data comes out: price jumps. Spreads widen and stops can fill at worse prices (slippage)."},{at:14,say:"The first spike is often reversed within minutes. Chasing it is how people get hurt."},{at:18,say:"Option 1: stay flat. Option 2: trade smaller. Option 3: wait and trade the retest once things settle."}],"Surprises move markets; the first spike is unreliable.");
})();

/* ---------------- orders ---------------- */
(function(){
  var a=walk([[0,0],[-36,9],[28,14]],2.8,5);
  reg("o_limit","Buy limit","Buy limit: buy cheaper than now",a,[
    {k:"hline",y:-30,c:K.blue,label:"BUY LIMIT 1.0970",at:0.5},{k:"hline",y:-52,c:K.dn,label:"STOP LOSS",at:0.5},{k:"hline",y:25,c:K.acc,label:"TAKE PROFIT",at:0.5},
    {k:"dot",x:7,y:-30,c:K.blue,label:"order fills",dy:16,at:7.3},{k:"dot",x:20,y:25,c:K.acc,label:"target hit",la:"l",at:20.5}],
    [{at:0.9,say:"Price is 1.1000. You think it will dip to support, so you place a buy limit below the market: buy only if price falls to 1.0970."},{at:7.3,say:"Price falls and touches 1.0970: the order fills automatically. The stop loss and take profit are already set."},{at:20.5,say:"Price rises to the take profit and the trade closes with a profit. You were not at the screen."}],"Limit orders buy below the price or sell above it.");
  var b=walk([[0,0],[2,3],[34,10],[18,5],[50,10]],2.4,9);
  reg("o_stop","Buy stop","Buy stop: buy only if price breaks upward",b,[
    {k:"hline",y:30,c:K.blue,label:"BUY STOP 1.1030",at:0.5},{k:"hline",y:12,c:K.dn,label:"STOP LOSS",at:0.5},{k:"hline",y:55,c:K.acc,label:"TAKE PROFIT",at:0.5},{k:"dot",x:11,y:30,c:K.blue,label:"breakout fills it",dy:16,at:11.3}],
    [{at:0.9,say:"Price sits just under a resistance. You want to buy only if it breaks above: a buy stop placed above the market."},{at:11.3,say:"Price breaks 1.1030, so the order fills. The break confirms strength, but you buy higher."},{at:26,say:"Stop orders chase moves. In fast markets they can fill at a worse price than you set (slippage)."}],"Stop orders buy above the price or sell below it.");
  var c=walk([[0,0],[20,6],[10,4],[48,8],[36,4],[70,8]],2.4,16),tr=[[0,-25],[6,-5],[9,-5],[14,23],[19,23],[27,23],[31,38],[35,38],[38,38]];
  reg("o_trail","Trailing stop","Trailing stop: the stop follows price",c,[
    {k:"dot",x:0,y:0,c:K.blue,label:"buy",dy:16,at:0},{k:"path",pts:tr.map(function(p){return[p[0],p[1]];}),c:K.dn,label:"trailing stop",at:1},{k:"dot",x:38,y:40,c:K.warn,label:"stop hit: profit locked",la:"l",at:38}],
    [{at:2,say:"You buy at 1.1000 with a trailing stop 25 pips behind the highest price."},{at:12,say:"As price makes new highs the stop moves up with it. It never moves down."},{at:30,say:"When price finally turns, it hits the stop at a profit. Trailing stops let winners run and still protect gains."}],"A stop that only moves in your favour.");
})();

/* ---------------- buy and sell ---------------- */
(function(){
  var l=walk([[0,0],[6,2],[42,9],[30,3],[54,4]],2.6,5);
  reg("long","Buy (long)","Going long: you buy and hope price rises",l,[{k:"dot",x:2,y:6,c:K.blue,label:"BUY at 1.1006",dy:16,at:2},{k:"zone",y1:6,y2:50,x1:2,x2:18,c:K.acc,label:"profit while price is above your entry",at:12},{k:"dot",x:18,y:52,c:K.acc,label:"SELL to close",la:"l",at:18}],
    [{at:2,say:"You expect the pair to rise, so you buy."},{at:12,say:"Price rises above your entry: every pip is profit."},{at:19,say:"You close by selling. Profit = exit price minus entry price. If price had fallen instead, you would be losing."}],"Buy low, sell higher.");
  var s=walk([[0,0],[-6,2],[-44,9],[-28,3],[-56,4]],2.6,8);
  reg("short","Sell (short)","Going short: you sell first and profit if price falls",s,[{k:"dot",x:2,y:-6,c:K.blue,label:"SELL at 1.0994",dy:-8,at:2},{k:"zone",y1:-50,y2:-6,x1:2,x2:18,c:K.acc,label:"profit while price is below your entry",at:12},{k:"dot",x:18,y:-52,c:K.acc,label:"BUY to close",la:"l",at:18}],
    [{at:2,say:"You expect the pair to fall, so you sell first. In forex you can do this as easily as buying."},{at:12,say:"Price drops below your entry: that gap is your profit."},{at:19,say:"You close by buying back lower. Profit = entry minus exit. Risk is the opposite: if price rises, you lose."}],"Sell high, buy back lower.");
})();

/* ---------------- structure (price action) ---------------- */
(function(){
  var kp=[[0,0],[50,6],[28,4],[80,6],[56,4],[110,6]],ix=idx(kp),cs=walk(kp,2.6,2);
  reg("bos","Break of structure","Break of structure (BOS)",cs,[{k:"dot",x:ix[1],y:50,c:K.acc,label:"swing high",at:ix[1]},{k:"dot",x:ix[2],y:28,c:K.blue,label:"swing low",dy:16,at:ix[2]},{k:"hline",y:50,c:K.warn,label:"last swing high",at:ix[2]},{k:"arrow",x:ix[3]-2,y:cs[ix[3]-2][3]-3,dir:"up",c:K.acc,label:"BOS: closes above",at:ix[3]-2}],
    [{at:ix[2],say:"Mark the last swing high. Price is pulling back."},{at:ix[3]-2,say:"Price closes above it: a break of structure. The uptrend continues. Wait for a pullback and buy with the trend."}],"Price breaks a swing in the trend direction.");
  var k2=[[0,0],[50,6],[28,4],[80,6],[40,5],[0,6]],i2=idx(k2),c2=walk(k2,2.6,5);
  reg("choch","Change of character","Change of character (CHoCH)",c2,[{k:"dot",x:i2[2],y:28,c:K.blue,label:"last higher low",dy:16,at:i2[2]},{k:"hline",y:28,c:K.warn,label:"last higher low",at:i2[3]},{k:"arrow",x:i2[4]-1,y:c2[i2[4]-1][3]-3,dir:"down",c:K.dn,label:"CHoCH: breaks the last low",at:i2[4]-1}],
    [{at:i2[3],say:"An uptrend: higher highs and higher lows. The last higher low is the line the buyers must defend."},{at:i2[4]-1,say:"Price breaks below it. The first time the market has made a lower low: a change of character. The trend may be turning. It is a warning, not a guarantee."}],"The first sign a trend may be ending.");
  var k3=[[0,0],[40,6],[15,4],[40,5],[12,4],[41,2],[56,2],[-6,7]],i3=idx(k3),c3=walk(k3,1.8,7);
  c3[i3[5]]=[c3[i3[5]][0],49,c3[i3[5]][2],38];
  reg("sweep","Liquidity sweep","Liquidity sweep (stop hunt)",c3,[{k:"hline",y:41,c:K.warn,label:"equal highs: stops of sellers sit above",at:i3[3]},{k:"arrow",x:i3[5],y:50,dir:"down",c:K.dn,label:"spike takes the stops, then reverses",at:i3[5]},{k:"hline",y:15,c:K.blue,label:"more stops below equal lows",at:i3[3]}],
    [{at:i3[3],say:"Price makes two equal highs. Many traders place stop orders just above them."},{at:i3[5],say:"Price spikes above the highs, triggers those stops, then falls back. Big players use that liquidity to fill their orders."},{at:i3[7],say:"It is an interpretation, not a law. The practical lesson: do not put your stop at the obvious level where everyone else puts it."}],"Where do the stop orders sit?");
  var cf=walk([[0,0],[-24,8]],2.5,5).concat(ohlc("-24,-22,-27,-23;-23,2,-24,0;0,30,-1,28;28,31,24,29;29,34,26,32;32,32.5,20,22;22,24,14,15"),walk([[15,0],[42,5]],2,4));
  reg("fvg","Fair value gap","Fair value gap (imbalance)",cf,[{k:"zone",y1:-22,y2:2,x1:9,x2:17,c:K.pur,label:"gap between candle 1 high and candle 3 low",at:11.2},{k:"dot",x:15,y:15,c:K.blue,label:"price returns into the gap",dy:16,at:15.4}],
    [{at:10,say:"A quick, strong move leaves a gap: candle 1's high and candle 3's low do not overlap. Almost no trading happened there."},{at:11.2,say:"That gap is called an imbalance, or fair value gap."},{at:15.4,say:"Price often comes back to fill part of it. Some traders look for entries there. The idea is popular but subjective: define rules and test them."}],"A fast move that skips prices.");
})();

/* ---------------- strategies ---------------- */
(function(){
  var kp=[[0,0],[60,14],[28,7],[96,12]],ix=idx(kp),cs=walk(kp,3,19);
  reg("s_pull","Trend pullback","Strategy 1: trend pullback",cs,[{k:"ma",n:20,type:"ema",c:K.warn,label:"EMA 20",at:20},{k:"dot",x:ix[2],y:28,c:K.blue,label:"ENTRY on bullish candle",dy:16,at:ix[2]+0.5},{k:"hline",y:20,c:K.dn,label:"STOP below swing low",at:ix[2]+0.5},{k:"hline",y:44,c:K.acc,label:"TARGET 2R",at:ix[2]+0.5}],
    [{at:10,say:"Step 1: higher time frame trend is up. Only look for buys."},{at:ix[2],say:"Step 2: wait for a pullback to the moving average or support. Do not chase."},{at:ix[2]+0.5,say:"Step 3: enter on a bullish candle. Stop below the swing low; target at least 2 times the risk."},{at:ix[3],say:"If the trade works, price resumes the trend. If not, you lose a small, planned amount."}],"Buy the dip in an uptrend.");
  var rg=walk([[10,0],[40,6],[12,6],[42,6],[14,6],[40,5]],2.2,6).concat(ohlc("41,62,40,60;60,68,58,66"),walk([[66,0],[100,6]],3,9));
  reg("s_break","Breakout","Strategy 2: range breakout",rg,[{k:"zone",y1:10,y2:44,c:K.blue,label:"range",x1:0,x2:28,at:20},{k:"dot",x:30,y:60,c:K.blue,label:"ENTRY after a strong close",dy:16,at:30.5},{k:"hline",y:36,c:K.dn,label:"STOP inside range",at:30.5},{k:"hline",y:90,c:K.acc,label:"TARGET",at:30.5}],
    [{at:20,say:"Mark a clear range: price touched the top and bottom at least twice."},{at:30,say:"A strong candle closes beyond the top. Wait for the close, because many breakouts are false."},{at:31,say:"Enter with the stop back inside the range. Avoid breakouts into big news."}],"Trade the move out of a range.");
  var rr=walk([[20,0],[60,6],[22,6],[60,6],[20,6],[58,6],[24,6]],2.4,9);
  reg("s_range","Range reversal","Strategy 3: range reversal",rr,[{k:"zone",y1:52,y2:66,c:K.dn,label:"sell zone",at:6},{k:"zone",y1:14,y2:28,c:K.acc,label:"buy zone",at:6},{k:"dot",x:6,y:60,c:K.dn,label:"SELL near top",at:17},{k:"dot",x:12,y:22,c:K.acc,label:"BUY near bottom",dy:16,at:12.5},{k:"hline",y:40,c:K.mut,label:"take profit mid-range",at:12.5}],
    [{at:6,say:"Price keeps rejecting the same top and bottom."},{at:12.5,say:"Buy near support, sell near resistance. Take profit at the middle or opposite edge. Stop outside the range."},{at:24,say:"Stop trading the range once a breakout candle appears."}],"Buy low, sell high inside the box.");
  var lb=walk([[0,0],[3,3],[-2,3],[3,3],[-1,3],[1,3]],1.4,3).concat(walk([[1,0],[34,4],[28,3],[60,5]],2.6,4));
  reg("s_london","London breakout","Strategy 4: London breakout",lb,[{k:"zone",y1:-4,y2:6,c:K.warn,label:"Asian session range",x1:0,x2:14,at:8},{k:"vline",x:15,c:K.blue,label:"London opens",at:14.5},{k:"dot",x:17,y:14,c:K.acc,label:"buy the break (trend agrees)",dy:-12,at:17.5},{k:"hline",y:-6,c:K.dn,label:"STOP",at:17.5}],
    [{at:8,say:"During the quiet Asian session, price makes a small range. Mark its high and low."},{at:15,say:"At London open volume arrives. Price breaks out of the range."},{at:17.5,say:"Trade the break in the direction of the higher time frame trend. Stop at the other side of the range."}],"Use the quiet hours to find the box.");
})();

/* ---------------- static anatomy figure ---------------- */
NX.W.candleAnatomy=function(h){
  var s='<svg viewBox="0 0 760 300" xmlns="http://www.w3.org/2000/svg">';
  function cndl(x,up,o,hi,lo,c,name){var col=up?K.acc:K.dn,t=Math.min(o,c),b=Math.max(o,c);
    s+='<line x1="'+x+'" x2="'+x+'" y1="'+hi+'" y2="'+lo+'" stroke="'+col+'" stroke-width="3"/><rect x="'+(x-26)+'" y="'+t+'" width="52" height="'+(b-t)+'" fill="'+col+'" rx="3"/>';
    s+=NX.txt(x,288,name,col,"middle",13,700);
  }
  cndl(170,true,200,30,255,70,"BULLISH (close above open)");cndl(560,false,70,30,255,200,"BEARISH (close below open)");
  function lab(x,y,tx,anchor,txt){s+='<line x1="'+x+'" x2="'+tx+'" y1="'+y+'" y2="'+y+'" stroke="'+K.mut+'" stroke-dasharray="3 3"/>'+NX.txt(tx+(anchor==="start"?6:-6),y+4,txt,K.fg,anchor,12);}
  lab(170,30,260,"start","HIGH: highest price");lab(196,70,260,"start","CLOSE");lab(196,200,260,"start","OPEN");lab(170,255,260,"start","LOW: lowest price");
  lab(534,70,460,"end","OPEN");lab(534,200,460,"end","CLOSE");lab(560,30,460,"end","HIGH");lab(560,255,460,"end","LOW");
  s+=NX.txt(170,55,"upper wick",K.mut,"end",11)+NX.txt(142,140,"body",K.fg,"end",12)+NX.txt(170,236,"lower wick",K.mut,"end",11);
  h.appendChild(NX.H("div","chartbox",s+"</svg>"));
};
})();

window.K_ACC=function(){return NX.K.acc;};window.K_BLUE=function(){return NX.K.blue;};window.K_WARN=function(){return NX.K.warn;};window.K_DN=function(){return NX.K.dn;};window.K_PUR=function(){return NX.K.pur;};
