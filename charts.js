/* Nector lesson viewer: chart renderer and animated "clip" player. No network, no libraries. */
(function(){
"use strict";
var NX=window.NX=window.NX||{};
var K=NX.K={bg:"#0b1119",panel:"#121b27",p2:"#1b2736",line:"#243244",fg:"#dfe7f1",mut:"#8a9bb0",acc:"#2ec4a0",dn:"#f0646a",warn:"#e0a53b",blue:"#5b93f5",pur:"#a78bfa"};
var BASE=1.1;
NX.px=function(p){return BASE+p/10000;};
NX.H=function(tag,cls,html){var e=document.createElement(tag);if(cls)e.className=cls;if(html!=null)e.innerHTML=html;return e;};
NX.rng=function(seed){var s=(seed>>>0)||1;return function(){s=(s*1664525+1013904223)>>>0;return s/4294967296;};};
function clamp(x,a,b){return Math.max(a,Math.min(b,x));}
NX.clamp=clamp;

/* walk([[start,0],[end,bars],...], vol, seed) -> candles [o,h,l,c] in pips */
NX.walk=function(kp,vol,seed){
  var r=NX.rng(seed||7),out=[],prev=kp[0][0];
  for(var i=1;i<kp.length;i++){
    var s=kp[i-1][0],e=kp[i][0],n=kp[i][1];
    for(var k=1;k<=n;k++){
      var c=s+(e-s)*k/n+(r()-0.5)*vol*(k===n&&i===kp.length-1?0.3:1.1);
      var o=prev;
      var hi=Math.max(o,c)+r()*vol*0.7,lo=Math.min(o,c)-r()*vol*0.7;
      out.push([o,hi,lo,c]);prev=c;
    }
  }
  return out;
};
/* ohlc("o,h,l,c;o,h,l,c") -> candles */
NX.ohlc=function(s){return s.split(";").map(function(x){return x.split(",").map(Number);});};
NX.join=function(){var o=[];for(var i=0;i<arguments.length;i++)o=o.concat(arguments[i]);return o;};
/* Make later candles follow on from the last close of an earlier series */
NX.shift=function(cs,d){return cs.map(function(c){return c.map(function(v){return v+d;});});};

function sma(a,n){var o=[],s=0;for(var i=0;i<a.length;i++){s+=a[i];if(i>=n)s-=a[i-n];o.push(i>=n-1?s/n:null);}return o;}
function ema(a,n){var o=[],k=2/(n+1),e=null;for(var i=0;i<a.length;i++){if(i<n-1){o.push(null);continue;}if(e==null){var s=0;for(var j=0;j<n;j++)s+=a[i-j];e=s/n;}else e=a[i]*k+e*(1-k);o.push(e);}return o;}
NX.sma=sma;NX.ema=ema;
function rsi(c,n){var o=[null],g=0,l=0;for(var i=1;i<c.length;i++){var d=c[i]-c[i-1],u=Math.max(d,0),w=Math.max(-d,0);
  if(i<=n){g+=u/n;l+=w/n;o.push(i===n?(l===0?100:100-100/(1+g/l)):null);}else{g=(g*(n-1)+u)/n;l=(l*(n-1)+w)/n;o.push(l===0?100:100-100/(1+g/l));}}return o;}
function atr(cs,n){var tr=cs.map(function(c,i){return i===0?c[1]-c[2]:Math.max(c[1]-c[2],Math.abs(c[1]-cs[i-1][3]),Math.abs(c[2]-cs[i-1][3]));});
  var o=[],a=null;for(var i=0;i<tr.length;i++){if(i<n-1){o.push(null);continue;}if(a==null){var s=0;for(var j=0;j<n;j++)s+=tr[i-j];a=s/n;}else a=(a*(n-1)+tr[i])/n;o.push(a);}return o;}

function esc(s){return String(s).replace(/&/g,"&amp;").replace(/</g,"&lt;");}
function txt(x,y,s,col,anchor,size,w){
  return '<text x="'+x.toFixed(1)+'" y="'+y.toFixed(1)+'" fill="'+col+'" font-size="'+(size||11)+'" font-weight="'+(w||600)+'" text-anchor="'+(anchor||"start")+
    '" style="paint-order:stroke;stroke:'+K.bg+';stroke-width:4px;stroke-linejoin:round">'+esc(s)+'</text>';
}
NX.txt=txt;

/* Render a candle chart. cs candles, o options: W,H,t,anns,sub,xr,fmt */
NX.chart=function(cs,o){
  o=o||{};
  var W=o.W||760,Ht=o.H||300,subH=o.sub?86:0,pl=56,pr=14,pt=12,pb=20;
  var N=cs.length,xr=o.xr==null?3:o.xr,t=o.t==null?N:o.t;
  var cw=(W-pl-pr)/(N+xr);
  var lo=1e9,hi=-1e9;
  cs.forEach(function(c){lo=Math.min(lo,c[2]);hi=Math.max(hi,c[1]);});
  var anns=o.anns||[];
  anns.forEach(function(a){["y","y1","y2"].forEach(function(k){if(a[k]!=null){lo=Math.min(lo,a[k]);hi=Math.max(hi,a[k]);}});
    if(a.pts)a.pts.forEach(function(p){lo=Math.min(lo,p[1]);hi=Math.max(hi,p[1]);});});
  var pv=(hi-lo)*0.09;lo-=pv;hi+=pv;
  var ph=Ht-pt-pb-(subH?subH+18:0);
  function X(i){return pl+(i+0.5)*cw;}
  function Y(v){return pt+(hi-v)/(hi-lo)*ph;}
  var fmt=o.fmt||function(v){return NX.px(v).toFixed(4);};
  var s='<svg viewBox="0 0 '+W+' '+Ht+'" xmlns="http://www.w3.org/2000/svg" role="img" aria-label="'+esc(o.alt||"Price chart")+'">';
  // grid
  var span=hi-lo,steps=[1,2,5,10,20,25,50,100,200,250,500,1000,2000,5000],st=steps[steps.length-1];
  for(var q=0;q<steps.length;q++){if(span/steps[q]<=6){st=steps[q];break;}}
  for(var g=Math.ceil(lo/st)*st;g<=hi;g+=st){var yy=Y(g);
    s+='<line x1="'+pl+'" x2="'+(W-pr)+'" y1="'+yy+'" y2="'+yy+'" stroke="'+K.line+'" stroke-width="1"/>'+txt(pl-6,yy+3.5,fmt(g),K.mut,"end",10,500);}
  // zones first (under candles)
  var tt=t;
  function vis(a){return tt>=(a.at||0)&&(a.until==null||tt<=a.until);}
  function op(a){return clamp((tt-(a.at||0))*1.6+0.2,0,1);}
  anns.forEach(function(a){
    if(!vis(a))return;
    var col=a.c||K.blue;
    if(a.k==="zone"){var x1=a.x1!=null?X(a.x1)-cw/2:pl,x2=a.x2!=null?X(a.x2)+cw/2:W-pr;
      s+='<g opacity="'+op(a)+'"><rect x="'+x1+'" y="'+Y(a.y2)+'" width="'+(x2-x1)+'" height="'+Math.max(2,Y(a.y1)-Y(a.y2))+'" fill="'+col+'" fill-opacity=".15" stroke="'+col+'" stroke-opacity=".55" stroke-dasharray="4 3"/>'+
        (a.label?txt(x1+6,Y(a.y2)+13,a.label,col,"start",11):"")+'</g>';}
  });
  if(o.bb)s+=o.bb(X,Y,tt);
  // candles
  for(var i=0;i<N;i++){
    if(tt<=i)break;
    var c=cs[i],up=c[3]>=c[0],col2=up?K.acc:K.dn,al=clamp((tt-i)*2,0.25,1);
    var bt=Y(Math.max(c[0],c[3])),bb=Y(Math.min(c[0],c[3])),bh=Math.max(1.5,bb-bt),bw=Math.max(2,cw*0.62);
    s+='<g opacity="'+al+'"><line x1="'+X(i)+'" x2="'+X(i)+'" y1="'+Y(c[1])+'" y2="'+Y(c[2])+'" stroke="'+col2+'" stroke-width="1.4"/>'+
       '<rect x="'+(X(i)-bw/2)+'" y="'+bt+'" width="'+bw+'" height="'+bh+'" fill="'+col2+'" rx="1"/></g>';
  }
  // other annotations
  var closes=cs.map(function(c){return c[3];});
  anns.forEach(function(a){
    if(!vis(a)||a.k==="zone")return;
    var col=a.c||K.blue,x,y;
    s+='<g opacity="'+op(a)+'">';
    if(a.k==="hline"){y=Y(a.y);s+='<line x1="'+pl+'" x2="'+(W-pr)+'" y1="'+y+'" y2="'+y+'" stroke="'+col+'" stroke-width="1.6" '+(a.dash===false?"":'stroke-dasharray="6 4"')+'/>'+
      (a.label?txt(W-pr-4,y-5,a.label,col,"end",11):"");}
    else if(a.k==="vline"){x=X(a.x);s+='<line x1="'+x+'" x2="'+x+'" y1="'+pt+'" y2="'+(pt+ph)+'" stroke="'+col+'" stroke-width="1.4" stroke-dasharray="3 4"/>'+(a.label?txt(x+4,pt+12,a.label,col,"start",11):"");}
    else if(a.k==="line"){var x1=X(a.x1),y1=Y(a.y1),x2=X(a.x2),y2=Y(a.y2);
      s+='<line x1="'+x1+'" y1="'+y1+'" x2="'+x2+'" y2="'+y2+'" stroke="'+col+'" stroke-width="2" '+(a.dash?'stroke-dasharray="6 4"':"")+'/>'+(a.label?txt(x2+(a.la==="l"?-6:6),y2+(a.dy||-6),a.label,col,a.la==="l"?"end":"start",11):"");}
    else if(a.k==="path"){var d=a.pts.map(function(p,j){return(j?"L":"M")+X(p[0]).toFixed(1)+" "+Y(p[1]).toFixed(1);}).join(" ");
      s+='<path d="'+d+'" fill="none" stroke="'+col+'" stroke-width="2.2" stroke-linejoin="round" '+(a.dash?'stroke-dasharray="6 4"':"")+'/>'+(a.label?txt(X(a.pts[a.pts.length-1][0])+6,Y(a.pts[a.pts.length-1][1])+4,a.label,col,"start",11):"");}
    else if(a.k==="arrow"){x=X(a.x);y=Y(a.y);var dn=a.dir==="down";
      s+='<path d="M'+x+' '+y+' l-6 '+(dn?-11:11)+' h12 z" fill="'+col+'"/>'+(a.label?txt(x,y+(dn?-17:27),a.label,col,"middle",11):"");}
    else if(a.k==="dot"){x=X(a.x);y=Y(a.y);s+='<circle cx="'+x+'" cy="'+y+'" r="5" fill="'+col+'" stroke="'+K.bg+'" stroke-width="2"/>'+
      (a.label?txt(x+(a.la==="l"?-9:9),y+(a.dy!=null?a.dy:4),a.label,col,a.la==="l"?"end":"start",11):"");}
    else if(a.k==="box"){var bx1=X(a.x1)-cw*0.55,bx2=X(a.x2)+cw*0.55,by1=Y(a.y2),by2=Y(a.y1);
      s+='<rect x="'+bx1+'" y="'+by1+'" width="'+(bx2-bx1)+'" height="'+(by2-by1)+'" fill="none" stroke="'+col+'" stroke-width="1.8" rx="4"/>'+
        (a.label?txt((bx1+bx2)/2,by1-6,a.label,col,"middle",11):"");}
    else if(a.k==="text"){s+=txt(X(a.x),Y(a.y),a.text,col,a.anchor||"start",a.size||11);}
    else if(a.k==="ma"){var arr=a.type==="ema"?ema(closes,a.n):sma(closes,a.n),dd="",lastI=-1;
      for(var m=0;m<N;m++){if(arr[m]==null||m>=tt)continue;dd+=(dd?"L":"M")+X(m).toFixed(1)+" "+Y(arr[m]).toFixed(1)+" ";lastI=m;}
      if(dd)s+='<path d="'+dd+'" fill="none" stroke="'+col+'" stroke-width="2"/>'+(a.label&&lastI>=0?txt(X(lastI)+6,Y(arr[lastI])+4,a.label,col,"start",11):"");}
    else if(a.k==="bb"){var mid=sma(closes,a.n),up2=[],dn2=[];
      for(var b=0;b<N;b++){if(mid[b]==null||b>=tt){continue;}var sd=0;for(var z=0;z<a.n;z++){var df=closes[b-z]-mid[b];sd+=df*df;}sd=Math.sqrt(sd/a.n);up2.push([b,mid[b]+a.m*sd]);dn2.push([b,mid[b]-a.m*sd]);}
      if(up2.length>1){var pu=up2.map(function(p,j){return(j?"L":"M")+X(p[0]).toFixed(1)+" "+Y(p[1]).toFixed(1);}).join(" "),
        pd=dn2.map(function(p,j){return(j?"L":"M")+X(p[0]).toFixed(1)+" "+Y(p[1]).toFixed(1);}).join(" "),
        pm=up2.map(function(p,j){return(j?"L":"M")+X(p[0]).toFixed(1)+" "+Y(mid[p[0]]).toFixed(1);}).join(" "),
        area=pu+" "+dn2.slice().reverse().map(function(p){return"L"+X(p[0]).toFixed(1)+" "+Y(p[1]).toFixed(1);}).join(" ")+"Z";
        s+='<path d="'+area+'" fill="'+col+'" fill-opacity=".10"/><path d="'+pu+'" fill="none" stroke="'+col+'" stroke-width="1.6"/><path d="'+pd+'" fill="none" stroke="'+col+'" stroke-width="1.6"/><path d="'+pm+'" fill="none" stroke="'+col+'" stroke-width="1" stroke-dasharray="3 3"/>';}}
    s+='</g>';
  });
  // sub panel
  if(subH){
    var y0=pt+ph+18,y1=y0+subH,type=o.sub;
    s+='<rect x="'+pl+'" y="'+y0+'" width="'+(W-pl-pr)+'" height="'+subH+'" fill="'+K.panel+'" stroke="'+K.line+'"/>';
    var vals,vlo,vhi,lines=[];
    if(type==="rsi"){vals=rsi(closes,14);vlo=0;vhi=100;}
    else if(type==="atr"){vals=atr(cs,14);var mx=0;vals.forEach(function(v){if(v!=null)mx=Math.max(mx,v);});vlo=0;vhi=mx*1.15||1;}
    else if(type==="macd"){var e12=ema(closes,12),e26=ema(closes,26),ml=e12.map(function(v,i){return v==null||e26[i]==null?null:v-e26[i];}),
      cl=ml.filter(function(v){return v!=null;}),sg=ema(cl,9),sig=[],k2=0;ml.forEach(function(v){if(v==null)sig.push(null);else sig.push(sg[k2++]);});
      var mm=0;ml.forEach(function(v){if(v!=null)mm=Math.max(mm,Math.abs(v));});vlo=-mm*1.2||-1;vhi=mm*1.2||1;vals=ml;lines=sig;}
    function SY(v){return y0+(vhi-v)/(vhi-vlo)*subH;}
    if(type==="rsi"){s+='<rect x="'+pl+'" y="'+SY(100)+'" width="'+(W-pl-pr)+'" height="'+(SY(70)-SY(100))+'" fill="'+K.dn+'" fill-opacity=".10"/><rect x="'+pl+'" y="'+SY(30)+'" width="'+(W-pl-pr)+'" height="'+(SY(0)-SY(30))+'" fill="'+K.acc+'" fill-opacity=".10"/>'+
      '<line x1="'+pl+'" x2="'+(W-pr)+'" y1="'+SY(70)+'" y2="'+SY(70)+'" stroke="'+K.mut+'" stroke-dasharray="3 3"/><line x1="'+pl+'" x2="'+(W-pr)+'" y1="'+SY(30)+'" y2="'+SY(30)+'" stroke="'+K.mut+'" stroke-dasharray="3 3"/>'+
      txt(pl-6,SY(70)+4,"70",K.mut,"end",10,500)+txt(pl-6,SY(30)+4,"30",K.mut,"end",10,500)+txt(pl+6,y0+13,"RSI 14",K.fg,"start",11);}
    if(type==="atr")s+=txt(pl+6,y0+13,"ATR 14 (average size of a candle, in pips)",K.fg,"start",11);
    if(type==="macd"){s+='<line x1="'+pl+'" x2="'+(W-pr)+'" y1="'+SY(0)+'" y2="'+SY(0)+'" stroke="'+K.mut+'" stroke-dasharray="3 3"/>'+txt(pl+6,y0+13,"MACD 12,26,9  (blue line, orange signal, bars = gap)",K.fg,"start",11);
      for(var h2=0;h2<N&&h2<tt;h2++){if(vals[h2]==null||lines[h2]==null)continue;var hv=vals[h2]-lines[h2];s+='<rect x="'+(X(h2)-cw*0.3)+'" y="'+Math.min(SY(0),SY(hv))+'" width="'+cw*0.6+'" height="'+Math.max(1,Math.abs(SY(hv)-SY(0)))+'" fill="'+(hv>=0?K.acc:K.dn)+'" fill-opacity=".55"/>';}
      var d2="";for(var j2=0;j2<N&&j2<tt;j2++){if(lines[j2]==null)continue;d2+=(d2?"L":"M")+X(j2).toFixed(1)+" "+SY(lines[j2]).toFixed(1)+" ";}
      if(d2)s+='<path d="'+d2+'" fill="none" stroke="'+K.warn+'" stroke-width="1.6"/>';}
    var dv="";for(var j=0;j<N&&j<tt;j++){if(vals[j]==null)continue;dv+=(dv?"L":"M")+X(j).toFixed(1)+" "+SY(vals[j]).toFixed(1)+" ";}
    if(dv)s+='<path d="'+dv+'" fill="none" stroke="'+(type==="macd"?K.blue:K.pur)+'" stroke-width="1.8"/>';
  }
  return s+'</svg>';
};

/* ---------- Clip player: animated demonstration with captions ---------- */
NX.Clip=function(host,cfg){
  var wrap=NX.H("div","clip");
  var head=NX.H("div","clip-h",'<span class="badge">&#9654; DEMO</span> <b>'+esc(cfg.title||"")+'</b>');
  var box=NX.H("div","clip-b");
  var cap=NX.H("div","clip-c");
  var ctl=NX.H("div","clip-t");
  var bPlay=NX.H("button","btn","Play"),bRe=NX.H("button","btn","Replay"),
      rg=NX.H("input"),sp=NX.H("select");
  rg.type="range";rg.min=0;rg.step=1;
  sp.innerHTML='<option value="0.6">Slow</option><option value="1" selected>Normal</option><option value="2">Fast</option>';
  ctl.appendChild(bPlay);ctl.appendChild(bRe);ctl.appendChild(rg);ctl.appendChild(sp);
  wrap.appendChild(head);wrap.appendChild(box);wrap.appendChild(cap);wrap.appendChild(ctl);host.appendChild(wrap);
  var cs=cfg.candles,N=cs.length,t=0,playing=false,hold=0,last=0,speed=1,rate=cfg.rate||2.4;
  var beats=(cfg.steps||[]).slice().sort(function(a,b){return a.at-b.at;});
  rg.max=N*20;
  function capFor(x){var c=cfg.intro||"";beats.forEach(function(b){if(x>=b.at-1e-6)c=b.say;});return c;}
  function render(){
    box.innerHTML=NX.chart(cs,{W:cfg.W||760,H:cfg.H||300,t:t,anns:cfg.anns,sub:cfg.sub,xr:cfg.xr,fmt:cfg.fmt,alt:cfg.title});
    cap.textContent=capFor(t);rg.value=Math.round(t*20);
    bPlay.textContent=playing?"Pause":(t>=N?"Done":"Play");
  }
  function tick(ts){
    if(!playing)return;
    var dt=Math.min(0.05,(ts-last)/1000);last=ts;
    if(ts<hold){requestAnimationFrame(tick);return;}
    var prev=t;t+=dt*rate*speed;
    for(var i=0;i<beats.length;i++){var b=beats[i];if(prev<b.at-1e-6&&t>=b.at){t=b.at;hold=ts+(b.hold==null?1700:b.hold)/speed;break;}}
    if(t>=N){t=N;playing=false;}
    render();
    if(playing)requestAnimationFrame(tick);
  }
  function play(){if(t>=N)t=0;playing=true;last=performance.now();hold=0;render();requestAnimationFrame(tick);}
  bPlay.onclick=function(){if(playing){playing=false;render();}else play();};
  bRe.onclick=function(){t=0;play();};
  rg.oninput=function(){playing=false;t=rg.value/20;render();};
  sp.onchange=function(){speed=parseFloat(sp.value);};
  render();
  if("IntersectionObserver" in window){
    var started=false,io=new IntersectionObserver(function(es){es.forEach(function(e){if(e.isIntersecting&&!started){started=true;setTimeout(play,350);}});},{threshold:0.55});
    io.observe(wrap);
  }
  wrap.__play=play;wrap.__stop=function(){playing=false;};
  return wrap;
};
})();
