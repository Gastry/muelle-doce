const $ = id => document.getElementById(id);
const slides = Array.from(document.querySelectorAll('.slide'));
const dots = document.querySelector('.dots');
const evidence = window.receiptEvidence;
for (const slide of slides) {
  const link = document.createElement('a');
  link.href = '#' + slide.id;
  link.setAttribute('aria-label', slide.querySelector('h1,h2').textContent);
  dots.append(link);
}
let active = 0;
function show() {
  active = Math.max(0, slides.findIndex(s => '#' + s.id === location.hash));
  slides.forEach((s, i) => {
    s.classList.toggle('active', i === active);
    if (i === active) dots.children[i].setAttribute('aria-current', 'step');
    else dots.children[i].removeAttribute('aria-current');
  });
  $('prev').disabled = active === 0;
  $('next').disabled = active === slides.length - 1;
  $('number').textContent = (active + 1) + ' / ' + slides.length;
  document.title = slides[active].querySelector('h1,h2').textContent + ' · Muelle Doce';
  window.scrollTo(0, 0);
}
function go(delta) {
  const target = slides[active + delta];
  if (target) location.hash = target.id;
}
$('prev').onclick = () => go(-1);
$('next').onclick = () => go(1);
window.addEventListener('hashchange', show);
window.addEventListener('keydown', e => {
  if (e.altKey || e.ctrlKey || e.metaKey) return;
  if (e.key === 'ArrowLeft') go(-1);
  if (e.key === 'ArrowRight') go(1);
});
show();

async function api(url, data) {
  const options = data === undefined ? {} : { method: 'POST', headers: {'Content-Type':'application/json'}, body: JSON.stringify(data) };
  const response = await fetch(url, options);
  if (!response.ok) throw new Error('HTTP ' + response.status);
  return response.json();
}
api('/api/capabilities').then(c => $('engine').textContent = 'Motor de esta sesión · ' + c.storage)
  .catch(() => $('engine').textContent = 'Motor de esta sesión sin conexión.');
for (let i=0; i<20; i++) $('pulses').append(document.createElement('i'));
$('run').onclick = async () => {
  $('run').disabled = true;
  $('runstate').textContent = 'Enviando la misma etiqueta desde veinte peticiones…';
  for (const cell of $('pulses').children) delete cell.dataset.result;
  for (const id of ['news', 'dupes', 'events']) $(id).textContent = '—';
  try {
    const session = await api('/api/sessions', {});
    const base = '/api/sessions/' + encodeURIComponent(session.id);
    const responses = await Promise.all(Array.from($('pulses').children, async cell => {
      const { outcome } = await api(base + '/scans', {code:'MD-011', condition:'ok'});
      cell.dataset.result = outcome;
      return outcome;
    }));
    const end = await api(base);
    const registered = responses.filter(r => r === 'registered').length;
    const duplicate = responses.filter(r => r === 'duplicate').length;
    const events = end.events.filter(e => e.kind === 'scan' && e.code === 'MD-011').length;
    $('news').textContent = registered;
    $('dupes').textContent = duplicate;
    $('events').textContent = events;
    if (registered !== 1 || duplicate !== 19 || events !== 1 || end.received !== 11)
      throw new Error('El resultado difiere del contrato');
    $('runstate').textContent = 'Verificado. El muelle ha pasado de 10 a 11 bultos recibidos.';
  } catch (e) { $('runstate').textContent = 'Prueba sin verificar. ' + e.message + '. Puedes volver a ejecutarla.'; }
  finally { $('run').disabled = false; }
};

const descriptions = {
  race:'Veinte peticiones HTTP simultáneas. Después de contar las respuestas, el test consulta de nuevo la API y cuenta los movimientos persistidos.',
  retry:'Un terminal repite la petición. El segundo resultado conserva los bultos, las marcas de tiempo y el historial de la primera lectura.',
  history:'El test empareja los códigos y las fechas de los bultos iniciales con los eventos de lectura. Esta aserción detectó la regresión histórica.'
};
function selectTest(key) {
  const test = evidence.tests[key];
  $('testname').textContent = test.name;
  $('testcode').textContent = test.code;
  $('testlink').href = test.url;
  $('explain').textContent = descriptions[key];
  document.querySelectorAll('[data-test]').forEach(button => button.setAttribute('aria-pressed', String(button.dataset.test === key)));
}
document.querySelectorAll('[data-test]').forEach(b => b.onclick = () => selectTest(b.dataset.test));
selectTest('race');
$('counts').textContent = evidence.total + ' casos xUnit superados en CI: ' + evidence.domain + ' de dominio y ' + evidence.http + ' de integración con ASP.NET Core y SQL Server. Abre tres ejemplos del código ejecutado.';
$('historyLink').href = $('alltests').href = evidence.run;
$('redResult').textContent = 'Falló · 10 lecturas esperadas, 0 encontradas';
$('greenResult').textContent = 'Pasó · 10 lecturas con su etiqueta y hora';
$('replay').onclick = async () => {
  $('replay').disabled = true;
  $('red').classList.add('waiting'); $('green').classList.add('waiting');
  const delay = ms => new Promise(resolve => setTimeout(resolve, ms));
  await delay(350); $('red').classList.remove('waiting');
  await delay(1050); $('green').classList.remove('waiting');
  $('replay').disabled = false;
};
