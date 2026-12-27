// Run with Playwright or set PW_PATH to a local Playwright module.
const {chromium}=require(process.env.PW_PATH || 'playwright')
const path=require('node:path')
const assert=require('node:assert/strict')
const {pathToFileURL}=require('node:url')
const models=require('../assets.json')
;(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true,args:['--disable-background-networking','--no-first-run']})
 try{
  const page=await browser.newPage({viewport:{width:1490,height:945},offline:true})
  const errors=[]
  page.on('pageerror',e=>errors.push(e.message))
  page.on('requestfailed',r=>errors.push(r.url()))
  await page.addInitScript(()=>Object.defineProperty(navigator,'clipboard',{value:{writeText:async t=>{window._text=t}}}))
  await page.goto(pathToFileURL(path.resolve(__dirname,'../index.html')).href)
  await page.waitForSelector('#image[src]')
  assert.match(await page.title(),/黄瓦重檐顶/)
  if(process.env.SCREENSHOT) await page.screenshot({path:process.env.SCREENSHOT})
  for(const item of models){
   await page.locator('.entry[data-id="'+item.id+'"]').click()
   await page.waitForFunction(s=>document.querySelector('#name').textContent===s,item.name)
   await page.evaluate(async()=>await Promise.all([...document.images].map(im=>im.decode())))
   assert.equal(await page.locator('#angles button').count(),7)
   for(const [lang,desired] of [['en',item.prompt],['cn',item.cn]]){
    await page.locator('#'+lang).click()
    await page.locator('#copy').click()
    assert.equal(await page.evaluate(()=>window._text),desired)
   }
   await page.locator('#path').click()
   let p=await page.evaluate(()=>window._text)
   assert.ok(p.includes(item.id)&&require('node:fs').existsSync(p),p)
   await page.locator('button[data-view="Sheet"]').click()
   await page.waitForFunction(()=>document.getElementById('image').src.endsWith('/Sheet.png'))
   assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth),1490)
  }
  await page.locator('.entry[data-id="Palace"]').click()
  await page.locator('#assembly').waitFor()
  assert.equal(await page.locator('#steps a').count(),6)
  await page.setViewportSize({width:390,height:844})
  await page.locator('#toggle').click()
  await page.locator('.entry[data-id="12_Sign"]').click()
  await page.waitForFunction(()=>document.getElementById('name').textContent==='开场信息牌')
  assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth),390)
  assert.deepEqual(errors,[])
  console.log('PASS offline file://, all 13 assets × 7 views, links, bilingual prompt buttons (mock clipboard), local paths, assembly, mobile navigation')
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
