/* Nector lesson viewer: builds a lesson page from blocks. */
(function(){
"use strict";
var NX=window.NX,H=NX.H;
window.LESSONS={};
window.L=function(id,o){window.LESSONS[id]=o;};
NX.clips={};
var root,embedded=!!(window.chrome&&window.chrome.webview);

function mkClip(name,host){var c=NX.clips[name];if(!c){host.appendChild(H("div","note","(clip missing: "+name+")"));return null;}return NX.Clip(host,c);}

var B={
  h:function(host,a){host.appendChild(H("h3","",a[1]));},
  p:function(host,a){host.appendChild(H("p","",a[1]));},
  list:function(host,a){host.appendChild(H("ul","",a[1].map(function(x){return"<li>"+x+"</li>";}).join("")));},
  note:function(host,a){host.appendChild(H("div","note",a[1]));},
  fig:function(host,a){var f=H("div","fig");if(a[3])f.appendChild(H("div","figt",a[3]));var body=H("div","figb");f.appendChild(body);
    if(NX.W[a[1]])NX.W[a[1]](body,a[2]||{});else body.textContent="(figure missing: "+a[1]+")";
    host.appendChild(f);},
  clip:function(host,a){var d=H("div","");host.appendChild(d);mkClip(a[1],d);},
  tabs:function(host,a){
    var w=H("div","tabs"),bar=H("div","tabbar"),pane=H("div","");w.appendChild(bar);w.appendChild(pane);host.appendChild(w);
    var cur=null;
    a[1].forEach(function(n,i){var b=H("button","tab",(NX.clips[n]&&NX.clips[n].tab)||n);
      b.onclick=function(){[].forEach.call(bar.children,function(x){x.classList.remove("on");});b.classList.add("on");pane.innerHTML="";cur=mkClip(n,pane);if(cur&&cur.__play)setTimeout(cur.__play,200);};
      bar.appendChild(b);});
    bar.children[0].classList.add("on");mkClip(a[1][0],pane);
  },
  ex:function(host,a){host.appendChild(H("div","ex",'<div class="tag">WORKED EXAMPLE</div>'+a[1]));},
  mist:function(host,a){host.appendChild(H("div","mist",'<div class="tag">COMMON MISTAKES</div><ul>'+a[1].map(function(x){return"<li>"+x+"</li>";}).join("")+"</ul>"));},
  key:function(host,a){host.appendChild(H("div","key",'<div class="tag">KEY TAKEAWAYS</div><ul>'+a[1].map(function(x){return"<li>"+x+"</li>";}).join("")+"</ul>"));},
  cards:function(host,a){var g=H("div","cards");a[1].forEach(function(c){var d=H("div","card",'<b>'+c[0]+'</b><span>'+c[1]+'</span>');if(c[2])d.style.borderTopColor=c[2];g.appendChild(d);});host.appendChild(g);},
  table:function(host,a){var t='<div class="tw"><table><thead><tr>'+a[1].map(function(x){return"<th>"+x+"</th>";}).join("")+"</tr></thead><tbody>"+a[2].map(function(r){return"<tr>"+r.map(function(x){return"<td>"+x+"</td>";}).join("")+"</tr>";}).join("")+"</tbody></table></div>";host.appendChild(H("div","",t));},
  steps:function(host,a){var g=H("div","steps");a[1].forEach(function(s,i){g.appendChild(H("div","st",'<div class="n">'+(s[0]||i+1)+'</div><div><b>'+s[1]+'</b><p>'+s[2]+'</p></div>'));});host.appendChild(g);}
};

function words(s){return(String(s).replace(/<[^>]+>/g," ").match(/\S+/g)||[]).length;}

function show(id){
  id=parseInt(id,10);var o=window.LESSONS[id];
  root.innerHTML="";window.scrollTo(0,0);
  if(!o){root.appendChild(H("div","note","This lesson has no illustrated version yet."));return;}
  var title=(window.TITLES&&window.TITLES[id])||("Lesson "+id);
  var lvl=/Beginner/.test(title)?"Beginner":/Intermediate/.test(title)?"Intermediate":/Advanced/.test(title)?"Advanced":/Expert/.test(title)?"Expert":/Reference/.test(title)?"Reference":"Guide";
  var wc=0;(o.blocks||[]).forEach(function(b){if(typeof b[1]==="string")wc+=words(b[1]);else if(Array.isArray(b[1]))wc+=words(JSON.stringify(b[1]));});
  var head=H("div","lh",'<div class="lvl l-'+lvl+'">'+lvl+'</div><h1>'+title.replace(/^\d+\.\s*/,"")+'</h1><div class="meta">Lesson '+id+' &middot; about '+Math.max(2,Math.round(wc/170)+2)+' min with the demos</div>');
  root.appendChild(head);
  if(o.lead)root.appendChild(H("div","lead",o.lead));
  (o.blocks||[]).forEach(function(b){try{B[b[0]](root,b);}catch(e){root.appendChild(H("div","note","Could not draw a block: "+e.message));}});
  root.appendChild(H("div","foot","Education only, not financial advice. Prices in the demos are made up to teach an idea; they are not real market data."));
  if(sel)sel.value=id;
  try{history.replaceState(null,"","#"+id);}catch(e){}
}
var sel=null;
window.showLesson=show;
document.addEventListener("DOMContentLoaded",function(){
  root=document.getElementById("root");
  if(!embedded){
    var bar=document.getElementById("nav");bar.style.display="flex";sel=H("select");
    Object.keys(window.LESSONS).map(Number).sort(function(a,b){return a-b;}).forEach(function(k){var o=H("option","",(window.TITLES&&window.TITLES[k])||("Lesson "+k));o.value=k;sel.appendChild(o);});
    sel.onchange=function(){show(sel.value);};
    var pv=H("button","btn","\u2039 Prev"),nx=H("button","btn","Next \u203A");
    pv.onclick=function(){if(sel.selectedIndex>0){sel.selectedIndex--;show(sel.value);}};nx.onclick=function(){if(sel.selectedIndex<sel.options.length-1){sel.selectedIndex++;show(sel.value);}};
    bar.appendChild(pv);bar.appendChild(sel);bar.appendChild(nx);
  }
  function fromHash(){var n=parseInt((location.hash||"").replace("#",""),10);show(n||1);}
  window.addEventListener("hashchange",fromHash);fromHash();
});
})();
