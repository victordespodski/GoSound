let player = document.getElementById('player');
player.addEventListener('loadedmetadata', function () {
    let position = Number(player.dataset.position);
    if (Number.isFinite(player.duration) && position < player.duration) player.currentTime = position;
});
document.getElementById('speed').addEventListener('change', function () { player.playbackRate = Number(this.value); });
let form = document.getElementById('progress-form');
if (form) form.addEventListener('submit', function () { document.getElementById('seconds').value = Math.floor(player.currentTime); });
player.addEventListener('error', function () { document.getElementById('player-error').textContent = 'Аудиото не може да бъде заредено. Проверете файла или опитайте отново.'; });
