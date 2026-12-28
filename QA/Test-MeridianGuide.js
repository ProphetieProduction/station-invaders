// Offline structure and interaction check for the local field guide.
const fs = require('node:fs')
const path = require('node:path')
const assert = require('node:assert/strict')
const vm = require('node:vm')
const html = fs.readFileSync(path.join(__dirname, 'Meridian.html'), 'utf8')
const markup = html.split('<script>')[0]
const checked = new Set()
function asset(ref) {
  if (ref.startsWith('#')) {
    assert(markup.includes('id="' + ref.slice(1) + '"'), ref)
    return
  }
  const file = path.resolve(__dirname, ref.split('#')[0])
  assert(fs.statSync(file).size > 0, ref)
  checked.add(file)
}
for (const m of markup.matchAll(/(?:src|href|poster)="([^"]+)"/g)) asset(m[1])
const nodes = new Map()
function make(dataset) {
  return { dataset, click() { this.onclick() }, setAttribute(k, v) { this[k] = String(v) },
           addEventListener(kind, callback) { this['on'+kind]=callback } }
}
for (const tag of markup.matchAll(/\sid="([^"]+)"/g)) {
  assert(!nodes.has(tag[1]))
  const el = make({})
  const content = markup.split('id="' + tag[1] + '"')[1]
  el.textContent = content.split('>')[1].split('<')[0]
  nodes.set(tag[1], el)
}
const get = id => nodes.get(id)
const keys = Array.from(markup.matchAll(/data-i="(\d+)"/g), m => make({i:m[1]}))
const films = Array.from(markup.matchAll(/data-film="(\w+)"[^>]*><img[^>]*src="([^"]+)"/g), m => {
  const b = make({film:m[1]})
  b.querySelector = () => ({src:m[2]})
  return b
})
assert.equal(keys.length,3)
assert.equal(films.length,3)
const guest=make({}), visitor=get('visitor')
visitor.querySelector = s=>s==='video'?guest:null
const nav=Array.from(markup.matchAll(/<a href="(#[^"]+)"/g), m => Object.assign(make({}), {hash:m[1]}))
const window=Object.assign(make({}),{location:{hash:'#visitor'}})
for(const player of [guest,get('film'),get('opening')]){
  player.pause=()=>{player.paused=true}
  player.play=()=>{player.paused=false;player.onplay();return Promise.resolve()}
}
vm.runInNewContext(html.split('<script>')[1].split('</script>')[0], {
  window, document:{getElementById:get,querySelectorAll:s=>s==='nav a'?nav:s==='[data-i]'?keys:films}
})
assert.equal(visitor.open,true)
visitor.open=false
nav.find(a=>a.hash==='#visitor').click()
assert.equal(visitor.open,true)
window.location.hash='#walk'
window.onhashchange()
assert.equal(get('walk').open,true)
guest.play()
assert.equal(get('film').paused,true)
visitor.open=false
visitor.ontoggle()
assert.equal(guest.paused,true)
get('opening').play()
assert.equal(guest.paused,true)
assert.equal(get('film').paused,true)
assert.equal(get('opening').paused,false)
guest.play()
assert.equal(get('opening').paused,true)
const unique = new Set()
for (const key of keys) {
  key.onclick()
  assert(get('keys').textContent.length>50)
  unique.add(get('keys').textContent)
}
assert.equal(unique.size,3)
for (const clip of films) {
  clip.onclick()
  assert.equal(guest.paused,true)
  assert.equal(films.filter(c=>c['aria-current']==='true').length,1)
  assert.equal(get('fileLink').href,get('film').src)
  assert(get('clipText').textContent.length>50)
  asset(get('film').src)
  asset(get('film').poster)
}
const first = get('photo').src
const photos = new Set()
do {
  assert(!photos.has(get('photo').src))
  assert.equal(get('full').href,get('photo').src)
  photos.add(get('photo').src)
  asset(get('photo').src)
  get('next').onclick()
} while (get('photo').src!==first)
get('prev').onclick()
assert.equal(get('photo').src,[...photos].at(-1))
assert(photos.size>=7)
assert.equal([...checked].filter(f=>f.endsWith('.mp4')).length,5)
console.log('Guide OK.', checked.size,'assets,',photos.size,'photos,',films.length+2,'movies and',keys.length,'controller layouts. DOM and playback stubbed.')
