// Preserve scroll positions for both the workspace container and the window.
(function () {
    "use strict";
    const storagePrefix="helpdesk:scroll:",pageKey=storagePrefix+window.location.pathname+window.location.search;
    let restored=false,saveFrame=0;
    if("scrollRestoration" in window.history)window.history.scrollRestoration="manual";
    function getContainer(){return document.querySelector(".hd-main-wrapper");}
    function savePosition(){
        if(!restored)return;const container=getContainer();
        try{sessionStorage.setItem(pageKey,JSON.stringify({x:window.scrollX,y:window.scrollY,cy:container?container.scrollTop:0}));}
        catch(error){/* Scroll persistence is an enhancement only. */}
    }
    function scheduleSave(){if(saveFrame)return;saveFrame=window.requestAnimationFrame(function(){saveFrame=0;savePosition();});}
    function restorePosition(){
        if(restored)return;restored=true;if(window.location.hash)return;
        let position;try{position=JSON.parse(sessionStorage.getItem(pageKey)||"null");}catch(error){return;}
        if(!position||!Number.isFinite(position.x)||!Number.isFinite(position.y))return;
        window.scrollTo({left:Math.max(0,position.x),top:Math.max(0,position.y),behavior:"instant"});
        const container=getContainer();
        if(container&&Number.isFinite(position.cy)&&position.cy>0)container.scrollTo({top:position.cy,behavior:"instant"});
    }
    document.addEventListener("scroll",scheduleSave,{capture:true,passive:true});
    window.addEventListener("pagehide",savePosition);window.addEventListener("beforeunload",savePosition);
    if(document.readyState==="loading")document.addEventListener("DOMContentLoaded",restorePosition,{once:true});else restorePosition();
})();
