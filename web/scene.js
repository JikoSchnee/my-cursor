const world=document.querySelector('#world');
function landscape(night){
 const base=world.closest('.card')?'card/':'';
 world.style.backgroundImage='url('+base+(night?'night.jpg':'day.jpg')+')';
}
