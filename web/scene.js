const world=document.querySelector('#world');
function landscape(night){
 world.style.backgroundImage=night?'url(night.jpg)':'url(day.jpg)';
}
