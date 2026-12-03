const $ = id => document.getElementById(id);
const slides = Array.from(document.querySelectorAll('.slide'));
const dots = document.querySelector('.dots');
const evidence = window.receiptEvidence;
const quantity = new Intl.NumberFormat('es-ES', {useGrouping:'always'});
if (Number.isInteger(evidence.schedules)) $('schedule-count').textContent = quantity.format(evidence.schedules);
if (Number.isInteger(evidence.transitions)) $('transition-count').textContent = quantity.format(evidence.transitions);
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
  if ($('pair-dialog').open || e.altKey || e.ctrlKey || e.metaKey) return;
  if (e.key === 'ArrowLeft') go(-1);
  if (e.key === 'ArrowRight') go(1);
});
show();

$('link-terminal').onclick = () => {
  const frame = $('pair-panel');
  if (!frame.hasAttribute('src')) frame.src = '/?view=enlazar';
  $('pair-dialog').showModal();
};
$('pair-panel').addEventListener('load', () => {
  $('pair-panel').contentDocument?.addEventListener('keydown', event => {
    if (event.key === 'Escape' && $('pair-dialog').open) {
      event.preventDefault();
      $('pair-dialog').close();
    }
  });
});
if (location.hash === '#caso' && new URLSearchParams(location.search).get('enlazar') === '1') {
  $('link-terminal').click();
}

$('race-shift').onclick = async () => {
  const button = $('race-shift');
  const names = {keep: 'Mantener los muelles', balance: 'Equilibrar la carga'};
  button.disabled = true;
  $('race-log').hidden = true;
  $('shift-wire').hidden = true;
  $('shift-result').textContent = 'Abriendo un turno y consultando su revisión…';
  for (const strategy of Object.keys(names)) {
    const output = $(strategy + '-status');
    output.textContent = 'Enviando…';
    delete output.dataset.status;
  }
  try {
    const session = await api('/api/sessions', {});
    const path = '/api/sessions/' + encodeURIComponent(session.id) + '/shift';
    const start = await fetch(path, {cache:'no-store'});
    if (!start.ok) throw new Error('HTTP ' + start.status);
    const etag = start.headers.get('etag');
    const before = await start.json();
    if (!etag) throw new Error('Falta la revisión inicial');
    const results = await Promise.all(Object.keys(names).map(async strategy => {
      const body = JSON.stringify({delay:30, strategy, reason:names[strategy] + ' tras revisar el turno'});
      const request = await fetch(path + '/decisions', {method:'POST',
        headers:{'Content-Type':'application/json','If-Match':etag},
        body});
      const output = $(strategy + '-status');
      output.textContent = 'HTTP ' + request.status;
      output.dataset.status = String(request.status);
      if (request.status === 412) {
        const problem = await request.json();
        $('shift-wire').querySelector('pre').textContent = [
          'POST ' + path + '/decisions', 'If-Match: ' + etag, body, '',
          'HTTP ' + request.status, 'Content-Type: ' + request.headers.get('content-type'),
          JSON.stringify(problem, null, 2)
        ].join('\n');
      }
      return {strategy, status:request.status};
    }));
    const after = await api(path);
    const winner = results.find(item => item.status === 200);
    if (!winner || !results.some(item => item.status === 412) || after.history.length !== 1 ||
        after.revision !== before.revision + 1 || after.history[0].strategy !== winner.strategy)
      throw new Error('El registro y las respuestas difieren del contrato');
    $('shift-result').textContent = 'Verificado. Revisión ' + after.revision + ' · 1 decisión guardada. ' +
      'El otro puesto recibe 412 y debe revisar la agenda actualizada.';
    $('race-log').href = '/?view=turno&session=' + encodeURIComponent(session.id);
    $('race-log').hidden = false;
    $('shift-wire').hidden = false;
  } catch (error) {
    $('shift-result').textContent = 'Prueba sin verificar. ' + error.message + '. Puedes repetirla.';
  } finally { button.disabled = false; }
};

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
  $('scan-wire').hidden = true;
  $('runstate').textContent = 'Enviando la misma etiqueta desde veinte peticiones…';
  for (const cell of $('pulses').children) delete cell.dataset.result;
  for (const id of ['news', 'dupes', 'events']) $(id).textContent = '—';
  try {
    const session = await api('/api/sessions', {});
    const base = '/api/sessions/' + encodeURIComponent(session.id);
    const body = JSON.stringify({code:'MD-011', condition:'ok'});
    const responses = await Promise.all(Array.from($('pulses').children, async cell => {
      const response = await fetch(base + '/scans', {method:'POST', headers:{'Content-Type':'application/json'}, body});
      if (!response.ok) throw new Error('HTTP ' + response.status);
      const report = await response.json();
      cell.dataset.result = report.outcome;
      return {status: response.status, outcome: report.outcome, received:report.session.received};
    }));
    const end = await api(base);
    const registered = responses.filter(r => r.outcome === 'registered').length;
    const duplicate = responses.filter(r => r.outcome === 'duplicate').length;
    const events = end.events.filter(e => e.kind === 'scan' && e.code === 'MD-011').length;
    $('news').textContent = registered;
    $('dupes').textContent = duplicate;
    $('events').textContent = events;
    if (registered !== 1 || duplicate !== 19 || events !== 1 || end.received !== 11)
      throw new Error('El resultado difiere del contrato');
    $('runstate').textContent = 'Verificado. El muelle ha pasado de 10 a 11 bultos recibidos.';
    const extracts = ['registered','duplicate'].map(outcome => {
      const report = responses.find(r => r.outcome === outcome);
      return 'HTTP ' + report.status + ' · outcome = "' + report.outcome + '" · session.received = ' + report.received;
    });
    $('scan-wire').querySelector('pre').textContent = [
      'POST ' + base + '/scans', 'Content-Type: application/json', body, '', 'Extractos de dos respuestas', ...extracts
    ].join('\n');
    $('scan-wire').hidden = false;
  } catch (e) { $('runstate').textContent = 'Prueba sin verificar. ' + e.message + '. Puedes volver a ejecutarla.'; }
  finally { $('run').disabled = false; }
};

const descriptions = {
  revision:'Dos confirmaciones compiten por la agenda. El test verifica el rechazo de la revisión obsoleta y cuenta exactamente una decisión en el historial leído de SQL Server.',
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
selectTest(evidence.tests.revision ? 'revision' : 'race');
$('counts').textContent = 'Pasaron ' + evidence.domain + ' pruebas de dominio y ' + evidence.http + ' de integración con SQL Server.' +
  (evidence.contract ? ' En la imagen Docker pasaron otras ' + evidence.contract + ' por HTTP y ' + evidence.browser + ' comprobaciones de navegador.' : '');
if (evidence.acceptanceRun) $('acceptance-tests').href = evidence.acceptanceRun;
if (!evidence.tests.revision) document.querySelector('[data-test="revision"]').hidden = true;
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
