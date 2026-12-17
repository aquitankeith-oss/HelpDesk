(function () {
    "use strict";
    function initScrollingFlag() {
        const root = document.documentElement; let timer = 0;
        document.addEventListener("scroll", function () {
            root.classList.add("is-scrolling"); window.clearTimeout(timer);
            timer = window.setTimeout(function () { root.classList.remove("is-scrolling"); }, 120);
        }, { capture: true, passive: true });
    }
    function initBentoCardMotion() {
        if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
        if (!window.matchMedia("(hover: hover) and (pointer: fine)").matches) return;
        const selector = [".hd-page-content .card",".hd-page-content .analytics-panel",".hd-page-content .stat-card",".landing-page .feature-card",".landing-page .workflow-step",".landing-page .about-detail-panel",".bento-contact-card",".auth-form-panel"].join(",");
        const interactiveTarget = "input, textarea, select, button, a, label";
        document.querySelectorAll(selector).forEach(function (card) {
            if (card.dataset.bentoBound === "1") return;
            card.dataset.bentoBound = "1"; card.classList.add("bento-interactive");
            let isPointerDown=false,startX=0,startY=0,frame=0,lastEvent=null;
            function render() {
                frame=0; const e=lastEvent;
                if(!e || document.documentElement.classList.contains("is-scrolling")) return;
                const rect=card.getBoundingClientRect(); if(!rect.width||!rect.height)return;
                const relX=(e.clientX-rect.left)/rect.width-.5, relY=(e.clientY-rect.top)/rect.height-.5;
                const rotateX=(-relY*2).toFixed(2), rotateY=(relX*2).toFixed(2);
                if(isPointerDown&&!e.target.closest(interactiveTarget)){
                    const dragX=Math.max(-8,Math.min(8,(e.clientX-startX)*.16)),dragY=Math.max(-8,Math.min(8,(e.clientY-startY)*.16));
                    card.classList.add("bento-is-dragging");
                    card.style.transform=`translate3d(${dragX.toFixed(1)}px,${dragY.toFixed(1)}px,0) perspective(900px) rotateX(${rotateX}deg) rotateY(${rotateY}deg) scale(1.008)`;
                } else card.style.transform=`translateY(-2px) perspective(900px) rotateX(${rotateX}deg) rotateY(${rotateY}deg)`;
            }
            card.addEventListener("pointermove",function(e){if(document.documentElement.classList.contains("is-scrolling"))return;lastEvent=e;if(!frame)frame=window.requestAnimationFrame(render);},{passive:true});
            card.addEventListener("pointerdown",function(e){if(e.button!==0||e.target.closest(interactiveTarget))return;isPointerDown=true;startX=e.clientX;startY=e.clientY;});
            function resetCard(){isPointerDown=false;lastEvent=null;if(frame){window.cancelAnimationFrame(frame);frame=0;}card.classList.remove("bento-is-dragging");card.style.transform="";}
            card.addEventListener("pointerup",resetCard);card.addEventListener("pointercancel",resetCard);card.addEventListener("pointerleave",resetCard);
        });
    }
    function markButtonProcessing(btn) {
        if(!btn||btn.classList.contains("is-processing")||btn.disabled)return;
        if(btn.hasAttribute("data-bs-dismiss")||btn.hasAttribute("data-toggle-password"))return;
        btn.dataset.bentoOrigHtml=btn.innerHTML;btn.classList.add("is-processing");btn.disabled=true;btn.setAttribute("aria-busy","true");document.body.classList.add("is-submitting");
        if(btn.form){btn.form.dataset.bentoBusy="true";btn.form.setAttribute("aria-busy","true");}
        const loadingLabel=btn.getAttribute("data-loading-text")||"Processing...";
        if(btn instanceof HTMLInputElement){btn.dataset.bentoOrigValue=btn.value;btn.value=loadingLabel;return;}
        const spinner=document.createElement("span");spinner.className="spinner-border spinner-border-sm";spinner.setAttribute("aria-hidden","true");
        const label=document.createElement("span");label.textContent=loadingLabel;
        btn.replaceChildren(spinner,label);
    }
    function initGlobalProcessingFeedback() {
        document.addEventListener("submit",function(event){
            const form=event.target;if(!(form instanceof HTMLFormElement)||event.defaultPrevented)return;
            if(form.dataset.bentoSubmitting==="true"){event.preventDefault();return;}
            form.dataset.bentoSubmitting="true";
            setTimeout(function(){
                if(event.defaultPrevented){delete form.dataset.bentoSubmitting;return;}
                const submitter=(event.submitter instanceof HTMLElement?event.submitter:null)||form.querySelector('button[type="submit"], input[type="submit"]');
                if(submitter)markButtonProcessing(submitter);
            },0);
        });
        document.addEventListener("click",function(event){const btn=event.target.closest("[data-processing-button]");if(!btn)return;setTimeout(function(){if(!event.defaultPrevented)markButtonProcessing(btn);},0);});
        window.addEventListener("pageshow",function(){
            document.body.classList.remove("is-submitting");
            document.querySelectorAll("form[data-bento-busy]").forEach(function(form){form.removeAttribute("aria-busy");delete form.dataset.bentoBusy;delete form.dataset.bentoSubmitting;});
            document.querySelectorAll(".btn.is-processing, button.is-processing, input.is-processing").forEach(function(btn){
                if(btn instanceof HTMLInputElement&&btn.dataset.bentoOrigValue){btn.value=btn.dataset.bentoOrigValue;delete btn.dataset.bentoOrigValue;}
                else if(btn.dataset.bentoOrigHtml){btn.innerHTML=btn.dataset.bentoOrigHtml;delete btn.dataset.bentoOrigHtml;}
                btn.classList.remove("is-processing");btn.disabled=false;btn.removeAttribute("aria-busy");
            });
        });
    }
    document.addEventListener("DOMContentLoaded",function(){initScrollingFlag();initBentoCardMotion();initGlobalProcessingFeedback();});
})();
