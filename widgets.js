/* Nector lesson viewer: interactive figures. */
(function(){
"use strict";
var NX=window.NX,K=NX.K,H=NX.H,W=NX.W={};
function S(host,label,min,max,step,val,fm,cb){
  var w=H("label","sl"),sp=H("span","",label),b=H("b",""),i=H("input");
  i.type="range";i.min=min;i.max=max;i.step=step;i.value=val;
  w.appendChild(sp);w.appendChild(b);w.appendChild(i);host.appendChild(w);
  function u(){b.textContent=fm?fm(+i.value):i.value;}
  i.oninput=function(){u();cb&&cb();};u();
  return i;
}
function money(x,d){var s=Math.abs(x).toLocaleString("en-US",{minimumFractionDigits:d==null?2:d,maximumFractionDigits:d==null?2:d});return(x<0?"-$":"$")+s;}
NX.money=money;
function seg(host,opts,cb,sel){
  var g=H("div","seg"),bs=[];
  opts.forEach(function(o,i){var b=H("button","btn"+(i===(sel||0)?" on":""),o);b.onclick=function(){bs.forEach(function(x){x.classList.remove("on");});b.classList.add("on");cb(i,o);};bs.push(b);g.appendChild(b);});
  host.appendChild(g);return g;
}
NX.seg=seg;NX.S=S;

/* ---- pair anatomy ---- */
W.pairBox=function(h){
  var out=H("div","out");
  var pr=S(h,"EUR/USD price",1.02,1.2,0.0005,1.1,function(v){return v.toFixed(4);},up);
  var am=S(h,"Amount of EUR",1000,100000,1000,10000,function(v){return v.toLocaleString("en-US")+" EUR";},up);
  h.appendChild(out);
  function up(){var p=+pr.value,a=+am.value;
    out.innerHTML='<div class="pair"><div class="pbox"><small>BASE</small><b>1 EUR</b></div><div class="eq">=</div><div class="pbox q"><small>QUOTE</small><b>'+p.toFixed(4)+' USD</b></div></div>'+
    '<p>Buying <b>'+a.toLocaleString("en-US")+' EUR</b> means paying <b>'+money(a*p)+'</b>. Selling them gives you the same dollars back.</p>'+
    '<p class="mut">Move the price slider up: each euro now costs more dollars, so the euro is getting stronger against the dollar.</p>';}
  up();
};

/* ---- bid / ask / spread with a live price ---- */
W.bidAsk=function(h){
  var spread=1.0,mid=0,pos=null,r=NX.rng(11),hist=[],timer=null;
  var svgHost=H("div","chartbox"),info=H("div","out"),bar=H("div","seg");
  var bBuy=H("button","btn go","Buy at ask"),bClose=H("button","btn","Close trade"),bRe=H("button","btn","Reset");
  seg(h,["Tight spread 0.2 pip","Normal 1 pip","Wide 3 pips"],function(i){spread=[0.2,1,3][i];pos=null;draw();},1);
  h.appendChild(svgHost);h.appendChild(info);bar.appendChild(bBuy);bar.appendChild(bClose);bar.appendChild(bRe);h.appendChild(bar);
  for(var i=0;i<60;i++){mid+=(r()-0.5)*0.8;hist.push(mid);}
  function draw(){
    var W2=760,Ht=220,pl=56,pr=80,lo=Math.min.apply(null,hist)-3,hi=Math.max.apply(null,hist)+3;
    function Y(v){return 10+(hi-v)/(hi-lo)*(Ht-20);}function X(i){return pl+i*(W2-pl-pr)/(hist.length-1);}
    var s='<svg viewBox="0 0 '+W2+' '+Ht+'" xmlns="http://www.w3.org/2000/svg">';
    var d="",d2="",d3="";hist.forEach(function(v,i){d+=(i?"L":"M")+X(i).toFixed(1)+" "+Y(v+spread/2).toFixed(1)+" ";d2+=(i?"L":"M")+X(i).toFixed(1)+" "+Y(v-spread/2).toFixed(1)+" ";});
    var ask=hist[hist.length-1]+spread/2,bid=hist[hist.length-1]-spread/2;
    s+='<path d="'+d+'" fill="none" stroke="'+K.dn+'" stroke-width="2"/><path d="'+d2+'" fill="none" stroke="'+K.acc+'" stroke-width="2"/>';
    s+='<rect x="'+(W2-pr+6)+'" y="'+Y(ask)+'" width="70" height="'+Math.max(2,Y(bid)-Y(ask))+'" fill="'+K.warn+'" fill-opacity=".35"/>';
    s+=NX.txt(W2-pr+8,Y(ask)-4,"ASK "+NX.px(ask).toFixed(5),K.dn,"start",11)+NX.txt(W2-pr+8,Y(bid)+14,"BID "+NX.px(bid).toFixed(5),K.acc,"start",11);
    s+=NX.txt(pl,16,"red = ask (you BUY here)   green = bid (you SELL here)   gap = spread",K.mut,"start",11,500);
    if(pos!=null)s+='<line x1="'+pl+'" x2="'+(W2-pr)+'" y1="'+Y(pos)+'" y2="'+Y(pos)+'" stroke="'+K.blue+'" stroke-dasharray="5 4"/>'+NX.txt(pl+4,Y(pos)-5,"your entry (bought at the ask)",K.blue,"start",11);
    svgHost.innerHTML=s+'</svg>';
    var txt='Spread now: <b>'+spread+' pip</b>. ';
    if(pos==null)txt+="Press <b>Buy at ask</b> and watch what happens to your profit straight away.";
    else{var pips=bid-pos;txt+='Open buy of 0.10 lot (about $1 per pip). Floating result: <b class="'+(pips>=0?"up":"dn")+'">'+money(pips)+'</b> ('+pips.toFixed(1)+' pips). '+(Math.abs(pips+spread)<0.001?"You start every trade this far in the red: that is the spread, the broker's cost.":"");}
    info.innerHTML=txt;
  }
  function step(){mid+=(r()-0.5)*0.8;hist.push(mid);hist.shift();draw();}
  bBuy.onclick=function(){if(pos==null)pos=hist[hist.length-1]+spread/2;draw();};
  bClose.onclick=function(){pos=null;draw();};bRe.onclick=function(){pos=null;draw();};
  draw();timer=setInterval(function(){if(!document.body.contains(h)){clearInterval(timer);return;}step();},500);
};

/* ---- pip ruler ---- */
W.pipRuler=function(h){
  var jp=false,lot=1,out=H("div","out"),ruler=H("div","ruler");
  var g=H("div","seg");h.appendChild(g);
  seg(g,["EUR/USD  1.10507","USD/JPY  150.234"],function(i){jp=i===1;up();});
  seg(h,["Standard 1.00 lot","Mini 0.10 lot","Micro 0.01 lot"],function(i){lot=[1,0.1,0.01][i];up();});
  var mv=S(h,"Price moves",-60,60,1,25,function(v){return(v>0?"+":"")+v+" pips";},up);
  h.appendChild(ruler);h.appendChild(out);
  function up(){
    ruler.innerHTML=jp?'<span class="d">1</span><span class="d">5</span><span class="d">0</span><span class="dot">.</span><span class="d">2</span><span class="d pip">3</span><span class="d pt">4</span>':
      '<span class="d">1</span><span class="dot">.</span><span class="d">1</span><span class="d">0</span><span class="d">5</span><span class="d pip">0</span><span class="d pt">7</span>';
    var pv=(jp?1000/150.234:10)*lot,m=+mv.value;
    out.innerHTML='<p><span class="chip pipc">pip</span> = the 4th decimal'+(jp?" (2nd decimal for yen pairs)":"")+'. <span class="chip ptc">pipette</span> = the extra 5th digit, a tenth of a pip.</p>'+
      '<p>One pip on <b>'+lot.toFixed(2)+' lot</b> is worth about <b>'+money(pv)+'</b>. A move of '+m+' pips is <b class="'+(m>=0?"up":"dn")+'">'+money(m*pv)+'</b> if you bought.</p>';
  }
  up();
};

/* ---- leverage and margin ---- */
W.leverage=function(h){
  var out=H("div","out"),meter=H("div","meter");
  var bal=S(h,"Account balance",500,10000,100,1000,money,up);
  var lv=S(h,"Leverage 1:",1,500,1,100,function(v){return"1:"+v;},up);
  var lots=S(h,"Position size",0.01,2,0.01,0.1,function(v){return v.toFixed(2)+" lot";},up);
  var mv=S(h,"Price moves AGAINST you",0,400,1,0,function(v){return v+" pips";},up);
  h.appendChild(meter);h.appendChild(out);
  function up(){
    var b=+bal.value,L=+lv.value,l=+lots.value,m=+mv.value,price=1.1;
    var notional=l*100000*price,margin=notional/L,pl=-m*10*l,eq=b+pl,free=eq-margin,ml=eq/margin*100;
    var state=ml<=50?"STOP OUT: the broker closes your trades":ml<=100?"MARGIN CALL warning":"Safe";
    var col=ml<=50?K.dn:ml<=100?K.warn:K.acc;
    var pct=NX.clamp(ml/400*100,0,100);
    meter.innerHTML='<div class="mt"><div class="mf" style="width:'+pct+'%;background:'+col+'"></div><i style="left:'+(50/400*100)+'%"></i><i style="left:25%" class="c"></i></div><div class="ml"><span>stop out 50%</span><span>margin call 100%</span><span>400%</span></div>';
    out.innerHTML='<div class="grid4"><div><small>Position value</small><b>'+money(notional,0)+'</b></div><div><small>Margin held</small><b>'+money(margin)+'</b></div><div><small>Equity</small><b class="'+(pl<0?"dn":"")+'">'+money(eq)+'</b></div><div><small>Margin level</small><b style="color:'+col+'">'+(isFinite(ml)?ml.toFixed(0):"-")+'%</b></div></div>'+
      '<p style="color:'+col+'"><b>'+state+'</b>'+(pl<0?' &mdash; floating loss '+money(pl)+'.':'')+'</p>'+
      '<p class="mut">Try it: keep leverage at 1:100 and raise the position size. The margin barely changes your risk; the <b>size</b> does. Leverage only decides how little deposit you need.</p>';
  }
  up();
};

/* ---- sessions in Nairobi / Kampala time (UTC+3) ---- */
W.sessions=function(h){
  var summer=false,out=H("div","out"),box=H("div","chartbox");
  seg(h,["Northern winter","Northern summer"],function(i){summer=i===1;draw();});
  h.appendChild(box);h.appendChild(out);
  var rows=[["Sydney",1,10,K.pur],["Tokyo",3,12,K.warn],["London",10,19,K.blue],["New York",15,24,K.acc]];
  function nowEA(){var d=new Date();return((d.getUTCHours()+3)%24)+d.getUTCMinutes()/60;}
  function draw(sim){
    var W2=760,Ht=230,pl=80,pr=16,tw=W2-pl-pr,x=function(hr){return pl+hr/24*tw;};
    var s='<svg viewBox="0 0 '+W2+' '+Ht+'" xmlns="http://www.w3.org/2000/svg">';
    for(var i=0;i<=24;i+=3)s+='<line x1="'+x(i)+'" x2="'+x(i)+'" y1="20" y2="'+(Ht-24)+'" stroke="'+K.line+'"/>'+NX.txt(x(i),Ht-8,(i<10?"0":"")+i+":00",K.mut,"middle",10,500);
    rows.forEach(function(r,j){var a=r[1],b=r[2];if(summer&&(r[0]==="London"||r[0]==="New York")){a-=1;b-=1;}
      s+=NX.txt(pl-8,36+j*40,r[0],K.fg,"end",12)+'<rect x="'+x(a)+'" y="'+(24+j*40)+'" width="'+(x(b)-x(a))+'" height="22" rx="5" fill="'+r[3]+'" fill-opacity=".55"/>';});
    var la=summer?9:10,lb=summer?18:19,na=summer?14:15,nb=summer?23:24;
    var oa=Math.max(la,na),ob=Math.min(lb,nb);
    s+='<rect x="'+x(oa)+'" y="20" width="'+(x(ob)-x(oa))+'" height="'+(Ht-44)+'" fill="'+K.warn+'" fill-opacity=".16" stroke="'+K.warn+'" stroke-dasharray="4 3"/>'+NX.txt((x(oa)+x(ob))/2,Ht-30,"OVERLAP "+oa+":00-"+ob+":00",K.warn,"middle",11);
    var n=sim==null?nowEA():sim;
    s+='<line x1="'+x(n)+'" x2="'+x(n)+'" y1="14" y2="'+(Ht-24)+'" stroke="'+K.fg+'" stroke-width="2"/>'+NX.txt(x(n)+5,14,(sim==null?"now: ":"")+Math.floor(n)+":"+("0"+Math.floor((n%1)*60)).slice(-2),K.fg,"start",11);
    box.innerHTML=s+'</svg>';
    var act=rows.filter(function(r){var a=r[1],b=r[2];if(summer&&(r[0]==="London"||r[0]==="New York")){a-=1;b-=1;}return n>=a&&n<b;}).map(function(r){return r[0];});
    out.innerHTML='At <b>'+Math.floor(n)+":"+("0"+Math.floor((n%1)*60)).slice(-2)+'</b> your time, open: <b>'+(act.join(" + ")||"none (very quiet)")+'</b>. '+(n>=oa&&n<ob?'<b class="up">London/New York overlap: the most active hours.</b>':"")+
      ' <button class="btn" id="simday">Sweep through a day</button>';
    out.querySelector("#simday").onclick=function(){var v=0,iv=setInterval(function(){v+=0.25;if(v>=24){clearInterval(iv);draw();return;}draw(v);},60);};
  }
  draw();
};

/* ---- position size ---- */
W.posCalc=function(h){
  var out=H("div","out"),box=H("div","chartbox");
  var bal=S(h,"Account balance",100,50000,100,5000,money,up);
  var rk=S(h,"Risk per trade",0.25,5,0.25,1,function(v){return v+"%";},up);
  var sl=S(h,"Stop loss distance",5,200,1,40,function(v){return v+" pips";},up);
  var pvs=[["EUR/USD ($10 per pip per lot)",10],["USD/JPY (about $6.67)",6.67],["GBP/JPY (about $6.67)",6.67],["USD/CAD (about $7.30)",7.3]];
  var pair=H("select");pvs.forEach(function(p,i){var o=H("option","",p[0]);o.value=i;pair.appendChild(o);});pair.onchange=up;
  var lw=H("label","sl");lw.appendChild(H("span","","Pair"));lw.appendChild(pair);h.appendChild(lw);
  h.appendChild(box);h.appendChild(out);
  function up(){
    var risk=+bal.value*(+rk.value)/100,pv=pvs[pair.value][1],lots=risk/(+sl.value*pv),r2=Math.floor(lots*100)/100;
    var W2=760,Ht=120,pl=20,tw=W2-40,s='<svg viewBox="0 0 '+W2+' '+Ht+'" xmlns="http://www.w3.org/2000/svg">';
    var sx=Math.min(+sl.value*2,320);
    s+='<line x1="'+pl+'" x2="'+(W2-20)+'" y1="60" y2="60" stroke="'+K.line+'" stroke-width="2"/>';
    s+='<rect x="'+(pl+250)+'" y="38" width="'+sx+'" height="44" fill="'+K.dn+'" fill-opacity=".25"/><rect x="'+(pl+250+sx)+'" y="38" width="'+Math.min(sx*2,tw-250-sx)+'" height="44" fill="'+K.acc+'" fill-opacity=".2"/>';
    s+='<line x1="'+(pl+250)+'" x2="'+(pl+250)+'" y1="28" y2="92" stroke="'+K.blue+'" stroke-width="3"/>'+NX.txt(pl+250,22,"ENTRY",K.blue,"middle",11)+NX.txt(pl+250+sx,104,"STOP -"+sl.value+" pips = lose "+money(risk,0),K.dn,"end",11)+NX.txt(pl+250+sx+10,104,"TARGET 2R = win "+money(risk*2,0),K.acc,"start",11);
    box.innerHTML=s+'</svg>';
    out.innerHTML='<div class="grid4"><div><small>Money at risk</small><b>'+money(risk)+'</b></div><div><small>Lots (raw)</small><b>'+lots.toFixed(3)+'</b></div><div><small>Lots to trade (rounded down)</small><b class="up">'+r2.toFixed(2)+'</b></div><div><small>Formula</small><b style="font-size:12px">'+risk.toFixed(0)+' / ('+sl.value+' x '+pv+')</b></div></div>'+
      '<p class="mut">Wider stop = smaller lot size. The stop goes where the idea is wrong; the lot size adjusts to fit your risk. Never the other way round.</p>';
  }
  up();
};

/* ---- reward to risk vs win rate ---- */
W.rrWin=function(h){
  var out=H("div","out"),box=H("div","chartbox");
  var rr=S(h,"Reward : risk  (1 : x)",0.5,5,0.1,2,function(v){return"1 : "+v.toFixed(1);},up);
  var wr=S(h,"Your win rate",20,80,1,40,function(v){return v+"%";},up);
  h.appendChild(box);h.appendChild(out);
  function up(){
    var R=+rr.value,w=+wr.value/100,be=1/(1+R),ex=w*R-(1-w);
    var W2=760,Ht=170,s='<svg viewBox="0 0 '+W2+' '+Ht+'" xmlns="http://www.w3.org/2000/svg">';
    s+='<rect x="40" y="60" width="680" height="26" rx="6" fill="'+K.p2+'"/>';
    s+='<rect x="40" y="60" width="'+680*be+'" height="26" rx="6" fill="'+K.dn+'" fill-opacity=".5"/>';
    s+='<line x1="'+(40+680*be)+'" x2="'+(40+680*be)+'" y1="44" y2="102" stroke="'+K.warn+'" stroke-width="3"/>'+NX.txt(40+680*be,38,"break-even "+(be*100).toFixed(1)+"%",K.warn,"middle",12);
    s+='<circle cx="'+(40+680*w)+'" cy="73" r="9" fill="'+(w>be?K.acc:K.dn)+'" stroke="'+K.bg+'" stroke-width="3"/>'+NX.txt(40+680*w,126,"you: "+(w*100).toFixed(0)+"%",w>be?K.acc:K.dn,"middle",12);
    s+=NX.txt(40,150,"0%",K.mut,"start",10)+NX.txt(720,150,"100%",K.mut,"end",10);
    box.innerHTML=s+'</svg>';
    out.innerHTML='<p>With a <b>1:'+R.toFixed(1)+'</b> reward-to-risk you only need to win <b>'+(be*100).toFixed(1)+'%</b> of trades to break even (before costs).</p>'+
      '<p>At '+(w*100).toFixed(0)+'% wins your average result is <b class="'+(ex>=0?"up":"dn")+'">'+(ex>=0?"+":"")+ex.toFixed(2)+'R per trade</b> ('+(ex>=0?"profitable":"losing")+' over many trades). Spreads and commission make the real line a little higher.</p>';
  }
  up();
};

/* ---- equity curve simulator ---- */
W.equitySim=function(h){
  var seed=5,out=H("div","out"),box=H("div","chartbox");
  var wr=S(h,"Win rate",20,80,1,45,function(v){return v+"%";},up);
  var rr=S(h,"Reward : risk",0.5,4,0.1,1.5,function(v){return"1 : "+v.toFixed(1);},up);
  var rk=S(h,"Risk per trade",0.5,10,0.5,1,function(v){return v+"%";},up);
  var b=H("button","btn go","Run 8 new random sequences");b.onclick=function(){seed+=17;up();};h.appendChild(b);
  h.appendChild(box);h.appendChild(out);
  function up(){
    var w=+wr.value/100,R=+rr.value,rk2=+rk.value/100,n=100,curves=[],r=NX.rng(seed),worst=0,fin=[],streak=0;
    for(var c=0;c<8;c++){var e=100,cur=[e],ls=0;for(var i=0;i<n;i++){if(r()<w){e*=1+rk2*R;ls=0;}else{e*=1-rk2;ls++;streak=Math.max(streak,ls);}cur.push(e);}curves.push(cur);fin.push(e);}
    var mx=Math.max.apply(null,[].concat.apply([],curves)),mn=Math.min.apply(null,[].concat.apply([],curves));
    var W2=760,Ht=230,pl=50;function X(i){return pl+i/n*(W2-pl-14);}function Y(v){return 12+(Math.log(mx)-Math.log(v))/(Math.log(mx)-Math.log(Math.max(mn,1)))*(Ht-34);}
    var s='<svg viewBox="0 0 '+W2+' '+Ht+'" xmlns="http://www.w3.org/2000/svg"><line x1="'+pl+'" x2="'+(W2-14)+'" y1="'+Y(100)+'" y2="'+Y(100)+'" stroke="'+K.mut+'" stroke-dasharray="4 4"/>'+NX.txt(pl-6,Y(100)+4,"100",K.mut,"end",10,500);
    var cols=[K.acc,K.blue,K.warn,K.pur,K.dn,"#7dd3fc","#f9a8d4","#bef264"];
    curves.forEach(function(cu,i){s+='<path d="'+cu.map(function(v,j){return(j?"L":"M")+X(j).toFixed(1)+" "+Y(v).toFixed(1);}).join(" ")+'" fill="none" stroke="'+cols[i]+'" stroke-width="1.8" stroke-opacity=".9"/>';});
    box.innerHTML=s+NX.txt(W2/2,Ht-4,"100 trades (log scale). Same rules, 8 different luck sequences.",K.mut,"middle",11,500)+'</svg>';
    var ex=w*R-(1-w),prof=fin.filter(function(v){return v>100;}).length;
    out.innerHTML='<p>Expectancy: <b class="'+(ex>=0?"up":"dn")+'">'+(ex>=0?"+":"")+ex.toFixed(2)+'R</b> per trade. '+prof+' of 8 sequences ended above the start; the longest losing streak shown was <b>'+streak+'</b> in a row; best end '+Math.round(Math.max.apply(null,fin))+', worst end '+Math.round(Math.min.apply(null,fin))+'.</p>'+
      '<p class="mut">Even a positive edge produces very different paths. Raise the risk to 10% and watch the same rules turn into a roller-coaster.</p>';
  }
  up();
};

/* ---- recovery from drawdown ---- */
W.ddCurve=function(h){
  var out=H("div","out"),box=H("div","chartbox");
  var ls=S(h,"Loss from your peak",5,90,1,20,function(v){return v+"%";},up);
  h.appendChild(box);h.appendChild(out);
  function up(){
    var L=+ls.value,need=L/(100-L)*100,W2=760,Ht=230,pl=50;
    function X(v){return pl+v/90*(W2-pl-14);}function Y(v){return Ht-22-Math.min(v,900)/900*(Ht-40);}
    var d="";for(var x=0;x<=90;x+=1.5){d+=(x?"L":"M")+X(x).toFixed(1)+" "+Y(x/(100-x)*100).toFixed(1)+" ";}
    var s='<svg viewBox="0 0 '+W2+' '+Ht+'" xmlns="http://www.w3.org/2000/svg"><path d="'+d+'" fill="none" stroke="'+K.blue+'" stroke-width="2.4"/>';
    [10,20,30,50,70,90].forEach(function(m){s+=NX.txt(X(m),Ht-6,m+"%",K.mut,"middle",10,500);});
    s+='<circle cx="'+X(L)+'" cy="'+Y(need)+'" r="7" fill="'+K.dn+'" stroke="'+K.bg+'" stroke-width="3"/>'+NX.txt(X(L)-10,Y(need)-10,"lose "+L+"% -> need +"+need.toFixed(1)+"%",K.dn,"end",12);
    box.innerHTML=s+NX.txt(8,14,"gain needed to get back to even",K.mut,"start",11,500)+'</svg>';
    out.innerHTML='<p>Lose <b>'+L+'%</b> and you need <b>+'+need.toFixed(1)+'%</b> just to return to where you started. The curve bends upwards: the deeper the hole, the harder the climb. This is why protecting capital comes before chasing profit.</p>';
  }
  up();
};

/* ---- correlation ---- */
W.corr=function(h){
  var mode=0,seed=3,out=H("div","out"),box=H("div","chartbox");
  seg(h,["Move together (+)","Move opposite (-)","Unrelated (0)"],function(i){mode=i;up();});
  h.appendChild(box);h.appendChild(out);
  function up(){
    var rho=[0.9,-0.9,0][mode],r=NX.rng(seed+mode*5),a=[0],b=[0],ra=[],rb=[];
    function g(){var u=r()+r()+r()+r()-2;return u;}
    for(var i=1;i<80;i++){var x=g(),y=rho*x+Math.sqrt(1-rho*rho)*g();ra.push(x);rb.push(y);a.push(a[i-1]+x);b.push(b[i-1]+y);}
    var ma=ra.reduce(function(p,c){return p+c;},0)/ra.length,mb=rb.reduce(function(p,c){return p+c;},0)/rb.length,sxy=0,sx=0,sy=0;
    for(i=0;i<ra.length;i++){sxy+=(ra[i]-ma)*(rb[i]-mb);sx+=Math.pow(ra[i]-ma,2);sy+=Math.pow(rb[i]-mb,2);}
    var cc=sxy/Math.sqrt(sx*sy),all=a.concat(b),mx=Math.max.apply(null,all),mn=Math.min.apply(null,all);
    var W2=760,Ht=220;function X(i){return 20+i/79*(W2-40);}function Y(v){return 14+(mx-v)/(mx-mn)*(Ht-30);}
    function P(arr,c){return'<path d="'+arr.map(function(v,j){return(j?"L":"M")+X(j).toFixed(1)+" "+Y(v).toFixed(1);}).join(" ")+'" fill="none" stroke="'+c+'" stroke-width="2.2" class="draw"/>';}
    box.innerHTML='<svg viewBox="0 0 '+W2+' '+Ht+'" xmlns="http://www.w3.org/2000/svg">'+P(a,K.blue)+P(b,K.warn)+NX.txt(24,16,"Pair A (blue)   Pair B (orange)",K.mut,"start",11,500)+'</svg>';
    out.innerHTML='Correlation of the two: <b class="'+(cc>0.5?"up":cc<-0.5?"dn":"")+'">'+cc.toFixed(2)+'</b> '+(mode===0?"&mdash; trading both in the same direction is close to one bet, so your risk is nearly doubled.":mode===1?"&mdash; buying both nearly cancels out (a hedge).":"&mdash; they live separate lives.")+
      ' <button class="btn" id="rnd">New random example</button>';
    out.querySelector("#rnd").onclick=function(){seed+=9;up();};
  }
  up();
};

/* ---- carry / swap ---- */
W.carry=function(h){
  var out=H("div","out");
  var lots=S(h,"Position size",0.1,5,0.1,1,function(v){return v.toFixed(1)+" lot";},up);
  var diff=S(h,"Interest gap you earn",0,10,0.25,4,function(v){return v.toFixed(2)+"% per year";},up);
  var days=S(h,"Days held",1,365,1,120,function(v){return v+" days";},up);
  var mv=S(h,"Exchange rate moves",-10,6,0.5,-4,function(v){return(v>0?"+":"")+v+"%";},up);
  h.appendChild(out);
  function up(){
    var n=+lots.value*65000,sw=n*(+diff.value/100)*(+days.value/365),pl=n*(+mv.value/100),net=sw+pl;
    out.innerHTML='<div class="grid4"><div><small>Position value (about)</small><b>'+money(n,0)+'</b></div><div><small>Swap earned</small><b class="up">'+money(sw)+'</b></div><div><small>Price result</small><b class="'+(pl<0?"dn":"up")+'">'+money(pl)+'</b></div><div><small>Net</small><b class="'+(net<0?"dn":"up")+'">'+money(net)+'</b></div></div>'+
      '<p class="mut">The slow income of a carry trade is easy to wipe out with one sharp fall. Set the move to -5% and see how long the swap would have to run to repay it.</p>';
  }
  up();
};

/* ---- risk-on / risk-off seesaw ---- */
W.riskMood=function(h){
  var box=H("div","seesaw");
  box.innerHTML='<div class="plank" id="pl"><div class="side L"><b>RISK-ON</b><span>buy: AUD, NZD, CAD, stocks</span></div><div class="side R"><b>RISK-OFF</b><span>buy: USD, JPY, CHF, gold</span></div></div><div class="pivot"></div>';
  h.appendChild(box);
  var cap=H("div","out","");
  seg(h,["Calm, optimistic markets","Fear and uncertainty"],function(i){set(i);});
  h.appendChild(cap);
  function set(i){box.querySelector("#pl").style.transform="rotate("+(i===0?-7:7)+"deg)";
    box.querySelector(".L").classList.toggle("hot",i===0);box.querySelector(".R").classList.toggle("hot",i===1);
    cap.innerHTML=i===0?"Investors take risk. Money flows to growth and commodity currencies (AUD, NZD, CAD). JPY and CHF are sold. Typical effect: AUD/JPY rises.":"Investors run for safety. Money flows to the dollar, yen, franc and gold. Typical effect: AUD/JPY falls, USD/JPY can fall, gold rises.";}
  set(0);
};

/* ---- EURGBP = EURUSD / GBPUSD ---- */
W.crossDerive=function(h){
  var out=H("div","out");
  var a=S(h,"EUR/USD",1.05,1.2,0.001,1.1,function(v){return v.toFixed(3);},up);
  var b=S(h,"GBP/USD",1.15,1.4,0.001,1.3,function(v){return v.toFixed(3);},up);
  h.appendChild(out);
  function up(){var c=+a.value/+b.value;
    out.innerHTML='<div class="pair"><div class="pbox"><small>EUR/USD</small><b>'+(+a.value).toFixed(3)+'</b></div><div class="eq">&divide;</div><div class="pbox"><small>GBP/USD</small><b>'+(+b.value).toFixed(3)+'</b></div><div class="eq">=</div><div class="pbox q"><small>EUR/GBP</small><b>'+c.toFixed(4)+'</b></div></div>'+
    '<p class="mut">The dollar cancels out. Raise EUR/USD or lower GBP/USD and EUR/GBP rises. If a cross moves strangely, check which of its two USD pairs is doing the work.</p>';}
  up();
};

/* ---- contract / value of a move ---- */
W.contract=function(h){
  var items=[["EUR/USD (forex)",100000,"per 1.0000, so $10 per pip",0.0001,"pip"],["XAU/USD (gold)",100,"ounces per lot",1,"$1 move"],["XAG/USD (silver)",5000,"ounces per lot",0.01,"1 cent"],["US Oil (WTI)",1000,"barrels per lot",0.01,"1 cent"]];
  var out=H("div","out"),sel=H("select");items.forEach(function(x,i){var o=H("option","",x[0]);o.value=i;sel.appendChild(o);});
  var lw=H("label","sl");lw.appendChild(H("span","","Instrument"));lw.appendChild(sel);h.appendChild(lw);
  var lots=S(h,"Position size",0.01,2,0.01,0.1,function(v){return v.toFixed(2)+" lot";},up);
  var mv=S(h,"Price moves by",1,100,1,10,function(v){return v+" units";},up);
  sel.onchange=up;h.appendChild(out);
  function up(){var it=items[sel.value],unit=it[3],mvv=+mv.value*unit,res=mvv*it[1]*(+lots.value);
    out.innerHTML='<p>Contract: <b>'+it[1].toLocaleString("en-US")+'</b> '+it[2]+'. A move of <b>'+(+mv.value)+' x '+it[4]+'</b> on <b>'+(+lots.value).toFixed(2)+' lot</b> is worth <b>'+money(res)+'</b>.</p><p class="mut">Contract sizes are typical. Always read your own broker\'s specification before trading.</p>';}
  up();
};

/* ---- rate decision surprise ---- */
W.rateGauge=function(h){
  var out=H("div","out"),act=1;
  var ex=S(h,"Market expects",-100,100,5,0,function(v){return v<-30?"a cut":v>30?"a hike":"no change";},up);
  seg(h,["Cut","Hold","Hike"],function(i){act=i;up();},1);
  h.appendChild(out);
  function up(){
    var a=[-100,0,100][act],sur=(a-(+ex.value))/2,col=sur>10?K.acc:sur<-10?K.dn:K.mut;
    out.innerHTML='<div class="gauge"><div class="gn" style="left:'+NX.clamp(50+sur/2,2,98)+'%;background:'+col+'"></div></div><div class="ml"><span>much more dovish than expected</span><span>as expected</span><span>much more hawkish</span></div>'+
      '<p style="color:'+col+'"><b>'+(Math.abs(sur)<10?"No surprise: little reaction, or even a reversal ('buy the rumour, sell the fact').":sur>0?"Hawkish surprise: the currency tends to rise.":"Dovish surprise: the currency tends to fall.")+'</b></p>'+
      '<p class="mut">Markets trade expectations. A hike that was fully expected is not news; a hold when a hike was expected is.</p>';
  }
  up();
};

/* ---- overfitting demo ---- */
W.overfit=function(h){
  var box=H("div","chartbox"),out=H("div","out"),shown=false;
  var b=H("button","btn go","Show the next, unseen data");h.appendChild(b);h.appendChild(box);h.appendChild(out);
  var r=NX.rng(21),a=[100],n=60,i;for(i=1;i<=n;i++)a.push(a[i-1]*(1+0.011+(r()-0.5)*0.004));
  var o=[a[n]];for(i=1;i<=40;i++)o.push(o[i-1]*(1+(r()-0.52)*0.02));
  function draw(){
    var all=a.concat(shown?o:[]),mx=Math.max.apply(null,all),mn=Math.min.apply(null,all),W2=760,Ht=210,tot=shown?n+40:n;
    function X(j){return 20+j/tot*(W2-40);}function Y(v){return 14+(mx-v)/(mx-mn)*(Ht-30);}
    var s='<svg viewBox="0 0 '+W2+' '+Ht+'" xmlns="http://www.w3.org/2000/svg"><path d="'+a.map(function(v,j){return(j?"L":"M")+X(j).toFixed(1)+" "+Y(v).toFixed(1);}).join(" ")+'" fill="none" stroke="'+K.acc+'" stroke-width="2.4"/>'+NX.txt(24,18,"Rules tuned until the past looked perfect",K.acc,"start",12);
    if(shown)s+='<path d="'+o.map(function(v,j){return(j?"L":"M")+X(n+j).toFixed(1)+" "+Y(v).toFixed(1);}).join(" ")+'" fill="none" stroke="'+K.dn+'" stroke-width="2.4"/><line x1="'+X(n)+'" x2="'+X(n)+'" y1="10" y2="'+(Ht-10)+'" stroke="'+K.mut+'" stroke-dasharray="4 4"/>'+NX.txt(X(n)+6,34,"new data the rules never saw",K.dn,"start",12);
    box.innerHTML=s+'</svg>';
    out.innerHTML=shown?"The beautiful curve was <b>curve-fitting</b>: the rules memorised noise in the old data. That is why you test on data the rules have never seen, then on a demo account.":"This is a backtest that looks too good to be true. Press the button.";
  }
  b.onclick=function(){shown=!shown;b.textContent=shown?"Hide":"Show the next, unseen data";draw();};
  draw();
};

/* ---- multi time frame ---- */
W.mtf=function(h){
  var step=0,box=H("div",""),out=H("div","out");
  var d1=NX.walk([[0,0],[160,26],[110,10],[260,22]],14,4);
  var h1=NX.walk([[110,0],[150,10],[118,6],[170,14]],5,9),m5=NX.walk([[152,0],[138,8],[154,6],[172,8]],2.4,3);
  seg(h,["1 Daily: direction","2 H1: the setup","3 M5: the entry"],function(i){step=i;up();});
  h.appendChild(box);h.appendChild(out);
  function up(){
    var a1=[];if(step===0)a1.push({k:"line",x1:2,y1:20,x2:56,y2:268,c:K.acc,label:"clear uptrend: only look for buys",la:"l",dy:-12});
    if(step>=1)a1.push({k:"box",x1:26,x2:36,y1:90,y2:270,c:K.warn,label:"pullback zoomed on H1"});
    var a2=[];if(step>=1)a2.push({k:"zone",y1:110,y2:122,c:K.blue,label:"support zone"});
    if(step>=2)a2.push({k:"box",x1:12,x2:30,y1:130,y2:180,c:K.warn,label:"entry zoomed on M5"});
    var a3=[];if(step>=2)a3.push({k:"dot",x:20,y:154,c:K.acc,label:"buy on the bullish break",dy:-10},{k:"hline",y:138,c:K.dn,label:"stop"},{k:"hline",y:186,c:K.acc,label:"target"});
    box.innerHTML='<div class="mt3"><div><div class="tf">DAILY - direction</div>'+NX.chart(d1,{W:760,H:170,anns:a1,xr:2})+'</div>'+
      '<div class="'+(step>=1?"":"dim")+'"><div class="tf">H1 - setup</div>'+NX.chart(h1,{W:760,H:150,anns:a2,xr:2})+'</div>'+
      '<div class="'+(step>=2?"":"dim")+'"><div class="tf">M5 - entry</div>'+NX.chart(m5,{W:760,H:150,anns:a3,xr:2})+'</div></div>';
    out.innerHTML=["Start on the biggest chart. The daily trend decides which side you are allowed to trade.","The middle chart shows where a pullback is likely to end: a support zone that fits the daily direction.","The small chart gives a precise entry and a tight stop, so you risk less for the same target."][step];
  }
  up();
};

/* ---- checklist ---- */
W.checklist=function(h,o){
  var items=o.items,out=H("div","out");
  items.forEach(function(t,i){var l=H("label","chk");var c=H("input");c.type="checkbox";c.onchange=up;l.appendChild(c);l.appendChild(H("span","",t));h.appendChild(l);});
  h.appendChild(out);
  function up(){var n=h.querySelectorAll("input:checked").length;out.innerHTML=n===items.length?'<b class="up">All yes. This trade fits your plan.</b>':'<b>'+n+' / '+items.length+'</b> &mdash; '+(o.rule||"all must be yes before you click Buy or Sell.");}
  up();
};

/* ---- diagrams: chain, hub, cycle ---- */
W.diagram=function(h,o){
  var t=o.type;
  if(t==="chain"){var c=H("div","chain");o.items.forEach(function(x,i){var d=H("div","node",x);d.style.animationDelay=(i*0.35)+"s";c.appendChild(d);if(i<o.items.length-1||o.loop){c.appendChild(H("div","arr",(o.loop&&i===o.items.length-1)?"&#8635;":"&#10132;"));}});h.appendChild(c);}
  else if(t==="hub"){var g=H("div","hub");g.appendChild(H("div","center",o.center));var w=H("div","spokes");o.items.forEach(function(x,i){var d=H("div","node",x);d.style.animationDelay=(i*0.3)+"s";w.appendChild(d);});g.appendChild(w);h.appendChild(g);}
  else if(t==="cycle"){var n=o.items.length,Wd=760,Ht=300,cx=Wd/2,cy=Ht/2,R=105,s='<svg viewBox="0 0 '+Wd+' '+Ht+'" xmlns="http://www.w3.org/2000/svg"><defs><marker id="ah" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="7" markerHeight="7" orient="auto"><path d="M0 0L10 5L0 10z" fill="'+K.mut+'"/></marker></defs>';
    s+='<circle cx="'+cx+'" cy="'+cy+'" r="'+R+'" fill="none" stroke="'+K.line+'" stroke-width="2" stroke-dasharray="8 6" class="spin"/>';
    s+=NX.txt(cx,cy+4,o.center||"",K.fg,"middle",13,700);
    o.items.forEach(function(x,i){var a=-Math.PI/2+i*2*Math.PI/n,px=cx+R*1.55*Math.cos(a)*1.25,py=cy+R*Math.sin(a)*1.0;px=cx+(R+0)*1.9*Math.cos(a);py=cy+R*Math.sin(a);
      s+='<circle cx="'+(cx+R*Math.cos(a))+'" cy="'+(cy+R*Math.sin(a))+'" r="8" fill="'+K.acc+'"/>'+NX.txt(cx+(R+18)*Math.cos(a)*(1.4),cy+(R+18)*Math.sin(a)+4,x,K.fg,Math.cos(a)>0.2?"start":Math.cos(a)<-0.2?"end":"middle",12);});
    h.appendChild(H("div","chartbox",s+"</svg>"));}
};

/* ---- glossary ---- */
W.glossary=function(h,o){
  var inp=H("input");inp.placeholder="Search a word, for example pip, margin, swap...";inp.className="srch";h.appendChild(inp);
  var list=H("div","gl");h.appendChild(list);
  function up(){var q=inp.value.toLowerCase();list.innerHTML="";o.terms.filter(function(t){return!q||t[0].toLowerCase().indexOf(q)>=0||t[1].toLowerCase().indexOf(q)>=0;}).forEach(function(t){list.appendChild(H("div","gi","<b>"+t[0]+"</b><span>"+t[1]+"</span>"));});}
  inp.oninput=up;up();
};

/* ---- pairs: typical daily range bars ---- */
W.pairsRange=function(h){
  var d=[["EUR/USD",60,90,"Fiber"],["GBP/USD",80,120,"Cable"],["USD/JPY",60,100,"Gopher"],["USD/CHF",45,75,"Swissie"],["AUD/USD",55,85,"Aussie"],["USD/CAD",60,90,"Loonie"],["NZD/USD",50,80,"Kiwi"]];
  var s='<svg viewBox="0 0 760 270" xmlns="http://www.w3.org/2000/svg">';
  d.forEach(function(r,i){var y=22+i*34,x=function(v){return 120+v/130*600;};
    s+=NX.txt(112,y+14,r[0],K.fg,"end",12)+'<rect x="120" y="'+y+'" width="600" height="20" rx="5" fill="'+K.p2+'"/><rect x="'+x(r[1])+'" y="'+y+'" width="'+(x(r[2])-x(r[1]))+'" height="20" rx="5" fill="'+(i===1?K.warn:K.blue)+'" fill-opacity=".8"/>'+NX.txt(x(r[2])+6,y+14,r[1]+"-"+r[2]+" pips  ("+r[3]+")",K.mut,"start",11,500);});
  h.appendChild(H("div","chartbox",s+NX.txt(120,262,"Typical daily range, rough and changing from year to year. Wider range = larger stops needed.",K.mut,"start",10,500)+"</svg>"));
};
})();
