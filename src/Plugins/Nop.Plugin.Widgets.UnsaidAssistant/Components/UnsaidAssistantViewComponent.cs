using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Nop.Core;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Widgets.UnsaidAssistant.Components;

/// <summary>
/// Renders the floating chat button + chat window before &lt;/body&gt; on every storefront page.
/// Plain HTML/CSS/JS (no libraries). The conversation is kept in sessionStorage, so it survives page navigation.
/// The page never receives the API key: it only talks to /unsaid-assistant/ask on this site.
/// </summary>
public class UnsaidAssistantViewComponent : NopViewComponent
{
    private readonly UnsaidAssistantSettings _settings;
    private readonly IWorkContext _workContext;

    public UnsaidAssistantViewComponent(UnsaidAssistantSettings settings, IWorkContext workContext)
    {
        _settings = settings;
        _workContext = workContext;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        if (!_settings.Enabled)
            return Content(string.Empty);

        var language = await _workContext.GetWorkingLanguageAsync();
        var ar = language.Rtl || language.UniqueSeoCode == "ar";
        var name = HtmlEncoder.Default.Encode(string.IsNullOrWhiteSpace(_settings.AssistantName) ? "UNSAID Assistant" : _settings.AssistantName);

        // UI text in ONE language: the language the shopper is browsing the store in
        var t = ar
            ? new[] { "مساعدة UNSAID", "متصل الآن", "اكتب رسالتك…", "إرسال", "إغلاق", "محادثة جديدة",
                      "أهلاً بك في UNSAID 🤍\nأنا هون لأساعدك تلاقي الحلو المناسب: هدية، اعتذار، شوق أو شكر. احكيلي لمين، وشو ميزانيتك.",
                      "بدي هدية لحبيبتي|شو بينفع مع القهوة؟|اشي حلو بأقل من ٥ دنانير|كيف التوصيل؟", "عذراً، صار في خطأ. جرّب مرة ثانية.", "عرض", "rtl", "ar" }
            : new[] { "UNSAID Concierge", "Online now", "Write a message…", "Send", "Close", "New chat",
                      "Welcome to UNSAID 🤍\nI'm here to help you find the right sweet — a gift, an apology, a little \"I miss you\" or a thank you. Tell me who it's for and your budget.",
                      "A gift for someone I love|Pastries for coffee|Something under 10 JOD|How does delivery work?", "Sorry, something went wrong. Please try again.", "View", "ltr", "en" };

        var html = Template
            .Replace("{{NAME}}", name)
            .Replace("{{ASK_URL}}", Url.RouteUrl(UnsaidAssistantDefaults.AskRouteName))
            .Replace("{{T_TITLE}}", t[0]).Replace("{{T_ONLINE}}", t[1]).Replace("{{T_PLACEHOLDER}}", t[2])
            .Replace("{{T_SEND}}", t[3]).Replace("{{T_CLOSE}}", t[4]).Replace("{{T_RESET}}", t[5])
            .Replace("{{T_WELCOME}}", JavaScriptEncoder.Default.Encode(t[6]))
            .Replace("{{T_CHIPS}}", JavaScriptEncoder.Default.Encode(t[7]))
            .Replace("{{T_ERROR}}", JavaScriptEncoder.Default.Encode(t[8]))
            .Replace("{{T_VIEW}}", t[9]).Replace("{{DIR}}", t[10]).Replace("{{LANG}}", t[11]);

        return new HtmlContentViewComponentResult(new HtmlString(html));
    }

    private const string Template = """
<div id="ua-root" dir="{{DIR}}" lang="{{LANG}}">
<style>
#ua-root{--w:var(--u-wine,#5b1722);--w2:var(--u-wine-2,#7a2434);--wd:var(--u-wine-deep,#3e0f18);--bl:var(--u-blush,#f4d9cc);--bl2:var(--u-blush-2,#eec3b4);--cr:var(--u-cream,#fcf3ea);--pp:var(--u-paper,#fffaf5);--ink:var(--u-ink,#4a1420);--mu:var(--u-muted,#86605f);--ln:#5b17221f;
  --serif:var(--u-serif,Georgia,serif);--sans:var(--u-sans,"Helvetica Neue",Arial,sans-serif);font-family:var(--sans);color:var(--ink)}
#ua-root[lang=ar]{--sans:Tahoma,"Segoe UI",Arial,sans-serif;--serif:Tahoma,"Segoe UI",Arial,sans-serif}
#ua-root *{box-sizing:border-box}
#ua-fab{position:fixed;bottom:24px;inset-inline-end:24px;z-index:99998;height:58px;min-width:58px;padding:0 20px 0 16px;border:0;border-radius:999px;cursor:pointer;display:flex;align-items:center;gap:10px;
  background:linear-gradient(135deg,var(--w2),var(--wd));color:#fbe9dc;box-shadow:0 14px 34px -10px #3e0f1899,0 2px 6px #3e0f1833;font:500 15px var(--serif);letter-spacing:.04em;transition:transform .25s ease,box-shadow .25s ease}
#ua-fab:hover{transform:translateY(-2px);box-shadow:0 18px 40px -10px #3e0f18aa}
#ua-fab svg{width:24px;height:24px;flex:none}
#ua-fab .ua-pulse{position:absolute;inset:0;border-radius:inherit;box-shadow:0 0 0 0 #7a243466;animation:ua-pulse 2.6s infinite}
#ua-root.open #ua-fab{transform:scale(.9);opacity:0;pointer-events:none}
@keyframes ua-pulse{0%{box-shadow:0 0 0 0 #7a243455}70%{box-shadow:0 0 0 16px #7a243400}100%{box-shadow:0 0 0 0 #7a243400}}
#ua-win{position:fixed;bottom:24px;inset-inline-end:24px;z-index:99999;width:392px;height:min(640px,calc(100vh - 48px));background:var(--pp);border-radius:26px;overflow:hidden;display:flex;flex-direction:column;
  box-shadow:0 30px 80px -20px #3e0f1866,0 4px 14px #3e0f181f;border:1px solid var(--ln);opacity:0;transform:translateY(18px) scale(.97);transform-origin:bottom right;pointer-events:none;transition:opacity .28s ease,transform .32s cubic-bezier(.2,.9,.3,1.2)}
#ua-root[dir=rtl] #ua-win{transform-origin:bottom left}
#ua-root.open #ua-win{opacity:1;transform:none;pointer-events:auto}
#ua-head{background:linear-gradient(135deg,var(--w),var(--wd));color:#fbe9dc;padding:18px 18px 16px;display:flex;align-items:center;gap:12px}
#ua-head .ua-av{width:42px;height:42px;border-radius:50%;background:var(--bl);color:var(--w);display:grid;place-items:center;font:600 18px var(--serif);flex:none;box-shadow:inset 0 0 0 2px #fbe9dc55}
#ua-head .ua-tt{flex:1;min-width:0}
#ua-head b{display:block;font:500 19px/1.15 var(--serif);letter-spacing:.03em}
#ua-head small{display:flex;align-items:center;gap:6px;font-size:12px;opacity:.85;margin-top:3px}
#ua-head small:before{content:"";width:7px;height:7px;border-radius:50%;background:#9be3a7;box-shadow:0 0 0 3px #9be3a733}
#ua-head button{background:#ffffff14;border:0;color:inherit;width:34px;height:34px;border-radius:50%;cursor:pointer;display:grid;place-items:center;transition:background .2s}
#ua-head button:hover{background:#ffffff2b}
#ua-head svg{width:17px;height:17px}
#ua-log{flex:1;overflow-y:auto;padding:18px 16px 8px;display:flex;flex-direction:column;gap:10px;background:radial-gradient(120% 60% at 100% 0,#f4d9cc55,transparent 60%),var(--pp);scroll-behavior:smooth}
.ua-row{display:flex;animation:ua-in .35s ease both}
.ua-row.me{justify-content:flex-end}
@keyframes ua-in{from{opacity:0;transform:translateY(8px)}to{opacity:1;transform:none}}
.ua-b{max-width:86%;padding:11px 14px;border-radius:18px;white-space:pre-wrap;line-height:1.55;font-size:14.5px;overflow-wrap:anywhere}
.ua-row.bot .ua-b{background:#fff;border:1px solid var(--ln);border-end-start-radius:6px;box-shadow:0 2px 10px -6px #4a142026}
.ua-row.me .ua-b{background:linear-gradient(135deg,var(--w2),var(--w));color:#fff6ef;border-end-end-radius:6px}
.ua-b[dir=rtl]{text-align:right}.ua-b[dir=ltr]{text-align:left}
.ua-typing{display:inline-flex;gap:5px;padding:14px 16px}
.ua-typing i{width:7px;height:7px;border-radius:50%;background:var(--w2);opacity:.35;animation:ua-dot 1.2s infinite}
.ua-typing i:nth-child(2){animation-delay:.15s}.ua-typing i:nth-child(3){animation-delay:.3s}
@keyframes ua-dot{0%,60%,100%{opacity:.25;transform:translateY(0)}30%{opacity:1;transform:translateY(-4px)}}
.ua-cards{display:flex;gap:10px;overflow-x:auto;padding:2px 2px 8px;scroll-snap-type:x mandatory;animation:ua-in .4s ease both}
.ua-card{flex:0 0 150px;scroll-snap-align:start;background:#fff;border:1px solid var(--ln);border-radius:18px;overflow:hidden;text-decoration:none;color:var(--ink);display:flex;flex-direction:column;transition:transform .2s,box-shadow .2s}
.ua-card:hover{transform:translateY(-3px);box-shadow:0 14px 28px -14px #4a142055}
.ua-card .ua-img{aspect-ratio:1/1;background:var(--bl) center/cover no-repeat}
.ua-card .ua-ci{padding:9px 11px 11px;display:flex;flex-direction:column;gap:4px;flex:1}
.ua-card .ua-cn{font:500 15px/1.2 var(--serif);display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;overflow:hidden}
.ua-card .ua-cp{font-size:13px;color:var(--w2);font-weight:600;margin-top:auto;display:flex;justify-content:space-between;align-items:center}
.ua-card .ua-cp span{font-size:11px;font-weight:500;color:var(--mu);border:1px solid var(--ln);border-radius:999px;padding:2px 8px}
.ua-chips{display:flex;flex-wrap:wrap;gap:7px;padding:2px 0 4px;animation:ua-in .4s ease both}
.ua-chip{border:1px solid var(--bl2);background:#fff9f5;color:var(--w);border-radius:999px;padding:7px 13px;font:13px var(--sans);cursor:pointer;transition:background .2s,border-color .2s,transform .2s}
.ua-chip:hover{background:var(--bl);border-color:var(--w2);transform:translateY(-1px)}
#ua-form{display:flex;align-items:flex-end;gap:8px;padding:12px;border-top:1px solid var(--ln);background:#fff}
#ua-in{flex:1;resize:none;border:1px solid var(--ln);border-radius:18px;padding:11px 14px;font:14.5px/1.4 var(--sans);color:var(--ink);background:var(--pp);outline:none;max-height:110px;min-height:44px;transition:border-color .2s,box-shadow .2s}
#ua-in:focus{border-color:var(--w2);box-shadow:0 0 0 3px #7a24341a}
#ua-send{width:44px;height:44px;border-radius:50%;border:0;background:var(--w);color:#fbe9dc;cursor:pointer;display:grid;place-items:center;flex:none;transition:background .2s,transform .2s}
#ua-send:hover{background:var(--w2);transform:scale(1.05)}
#ua-send:disabled{opacity:.45;cursor:default;transform:none}
#ua-send svg{width:19px;height:19px}
#ua-root[dir=rtl] #ua-send svg{transform:scaleX(-1)}
@media (max-width:520px){
  #ua-win{inset:0;width:100%;height:100%;border-radius:0;bottom:0}
  #ua-fab{bottom:16px;inset-inline-end:16px;padding:0;width:56px;justify-content:center}
  #ua-fab .ua-lbl{display:none}
}
@media (prefers-reduced-motion:reduce){#ua-root *{animation:none!important;transition:none!important}}
</style>
<button id="ua-fab" type="button" aria-label="{{T_TITLE}}" aria-controls="ua-win" aria-expanded="false"><span class="ua-pulse"></span>
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"><path d="M12 20.5s-7.5-4.6-7.5-10A4.3 4.3 0 0 1 12 7.6a4.3 4.3 0 0 1 7.5 2.9c0 5.4-7.5 10-7.5 10z"/></svg>
  <span class="ua-lbl">{{T_TITLE}}</span></button>
<section id="ua-win" role="dialog" aria-label="{{NAME}}" aria-modal="false">
  <header id="ua-head"><div class="ua-av">U</div><div class="ua-tt"><b>{{NAME}}</b><small>{{T_ONLINE}}</small></div>
    <button type="button" id="ua-reset" title="{{T_RESET}}" aria-label="{{T_RESET}}"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"><path d="M4 12a8 8 0 1 0 2.4-5.7M4 4v4h4"/></svg></button>
    <button type="button" id="ua-close" title="{{T_CLOSE}}" aria-label="{{T_CLOSE}}"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"><path d="M6 6l12 12M18 6L6 18"/></svg></button></header>
  <div id="ua-log" aria-live="polite"></div>
  <form id="ua-form"><textarea id="ua-in" rows="1" maxlength="500" placeholder="{{T_PLACEHOLDER}}" aria-label="{{T_PLACEHOLDER}}"></textarea>
    <button id="ua-send" type="submit" aria-label="{{T_SEND}}"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="M5 12h13M13 6l6 6-6 6"/></svg></button></form>
</section>
<script>
(function(){
  var URL_ASK="{{ASK_URL}}", KEY="unsaid-chat-v2", WELCOME="{{T_WELCOME}}", CHIPS="{{T_CHIPS}}".split("|"), ERR="{{T_ERROR}}", VIEW="{{T_VIEW}}";
  var root=document.getElementById("ua-root"), log=document.getElementById("ua-log"), input=document.getElementById("ua-in"), send=document.getElementById("ua-send"), fab=document.getElementById("ua-fab");
  var state; try{state=JSON.parse(sessionStorage.getItem(KEY))}catch(e){}
  if(!state||!state.items) state={open:false,items:[],last:[]};
  var busy=false;
  function save(){try{state.items=state.items.slice(-40);sessionStorage.setItem(KEY,JSON.stringify(state))}catch(e){}}
  function dirOf(t){return /[\u0600-\u06FF]/.test(t)?"rtl":"ltr"}
  function scroll(){log.scrollTop=log.scrollHeight}
  function bubble(text,who){var r=document.createElement("div");r.className="ua-row "+who;var b=document.createElement("div");b.className="ua-b";b.dir=dirOf(text);b.textContent=String(text||"").replace(/\*\*/g,"");r.appendChild(b);log.appendChild(r);return r}
  function cards(list){if(!list||!list.length)return;var w=document.createElement("div");w.className="ua-cards";list.forEach(function(p){
      var a=document.createElement("a");a.className="ua-card";a.href=p.url;var im=document.createElement("div");im.className="ua-img";if(p.image)im.style.backgroundImage="url('"+String(p.image).replace(/'/g,"%27")+"')";a.appendChild(im);
      var ci=document.createElement("div");ci.className="ua-ci";var n=document.createElement("div");n.className="ua-cn";n.textContent=p.name;var pr=document.createElement("div");pr.className="ua-cp";pr.appendChild(document.createTextNode(p.price));var v=document.createElement("span");v.textContent=VIEW;pr.appendChild(v);
      ci.appendChild(n);ci.appendChild(pr);a.appendChild(ci);w.appendChild(a)});log.appendChild(w)}
  function chips(list){if(!list||!list.length)return;var w=document.createElement("div");w.className="ua-chips";list.forEach(function(q){var b=document.createElement("button");b.type="button";b.className="ua-chip";b.textContent=q;b.dir=dirOf(q);b.onclick=function(){w.remove();ask(q)};w.appendChild(b)});log.appendChild(w)}
  function render(){log.innerHTML="";if(!state.items.length){bubble(WELCOME,"bot");chips(CHIPS)}
    state.items.forEach(function(it,i){bubble(it.text,it.role==="user"?"me":"bot");if(it.products)cards(it.products);if(i===state.items.length-1&&it.role==="assistant")chips(it.suggestions)});scroll()}
  function setOpen(o){state.open=o;root.classList.toggle("open",o);fab.setAttribute("aria-expanded",o);save();if(o){render();setTimeout(function(){input.focus()},250)}}
  function ask(text){text=(text||"").trim();if(!text||busy)return;busy=true;send.disabled=true;
    var chipsEl=log.querySelector(".ua-chips:last-child");if(chipsEl)chipsEl.remove();
    var history=state.items.slice(-6).map(function(i){return{role:i.role,text:i.text}});
    state.items.push({role:"user",text:text});save();bubble(text,"me");input.value="";autosize();
    var t=document.createElement("div");t.className="ua-row bot";t.innerHTML='<div class="ua-b ua-typing"><i></i><i></i><i></i></div>';log.appendChild(t);scroll();
    fetch(URL_ASK,{method:"POST",headers:{"Content-Type":"application/json"},credentials:"same-origin",body:JSON.stringify({message:text,history:history,lastProductIds:state.last||[]})})
      .then(function(r){return r.json()}).then(function(r){t.remove();
        var item={role:"assistant",text:r.reply||ERR,products:r.products||[],suggestions:r.suggestions||[]};state.items.push(item);
        if(item.products.length)state.last=item.products.map(function(p){return p.id});save();
        bubble(item.text,"bot");cards(item.products);chips(item.suggestions);scroll()})
      .catch(function(){t.remove();bubble(ERR,"bot");scroll()})
      .then(function(){busy=false;send.disabled=false})}
  function autosize(){input.style.height="auto";input.style.height=Math.min(input.scrollHeight,110)+"px"}
  input.addEventListener("input",function(){autosize();input.dir=input.value?dirOf(input.value):""});
  input.addEventListener("keydown",function(e){if(e.key==="Enter"&&!e.shiftKey){e.preventDefault();ask(input.value)}});
  document.getElementById("ua-form").onsubmit=function(e){e.preventDefault();ask(input.value)};
  fab.onclick=function(){setOpen(true)};
  document.getElementById("ua-close").onclick=function(){setOpen(false)};
  document.getElementById("ua-reset").onclick=function(){state={open:true,items:[],last:[]};save();render()};
  document.addEventListener("keydown",function(e){if(e.key==="Escape"&&state.open)setOpen(false)});
  if(state.open)setOpen(true);
})();
</script>
</div>
""";
}
