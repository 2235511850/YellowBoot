/* 在本目录运行 node browser_test.cjs。使用一次性 Chrome 配置，离线检查。 */
const fs=require('node:fs'),path=require('node:path'),os=require('node:os')
const {pathToFileURL}=require('node:url')
const {spawnSync}=require('node:child_process')
const tmp=fs.mkdtempSync(path.join(os.tmpdir(),'yellowboot-m1-'))
const chrome=path.join(process.env.LOCALAPPDATA,'Google/Chrome/Application/chrome.exe')
try{
 if(process.argv.includes('--capture')){
 const shot=spawnSync(chrome,['--headless','--disable-gpu','--no-first-run','--disable-background-networking','--no-default-browser-check','--user-data-dir='+tmp,'--window-size=1260,1020','--screenshot='+path.resolve('workspace.png'),pathToFileURL(path.resolve('index.html')).href],{timeout:20000,windowsHide:true})
 if(shot.status!==0)throw Error('capture')
}
const html=fs.readFileSync('index.html','utf8').replace('<html lang="zh-CN">','<html lang="zh-CN"><base href="'+pathToFileURL(process.cwd()+path.sep).href+'">')
 const test=`<script>
 try{
 function expect(b){if(!b)throw Error('检查失败')}
 expect(document.body.dataset.ready==='yes')
 const pixels=()=>native.canvas.toDataURL()
 expect(mode===3)
$('modes').children[1].click();expect(mode===1)
$('modes').children[2].click();expect(mode===2)
$('modes').children[0].click();expect($('ref').hidden)
$('modes').children[3].click();expect(!$('ref').hidden)
$('trail').click();expect(!$('trail').checked)
$('slow').click();expect(playing&&slow);$('slow').click();expect(!playing)
const before=pixels()
 $('poses').children[2].click();expect(before!==pixels())
 $('hands').children[1].click();expect(hand==='张开')
 $('bones').click();expect(!$('bones').checked)
 $('hide').click();const hidden=pixels();$('hide').click();expect(hidden!==pixels())
 $('flip').click();expect($('flip').checked)
 $('reset').click();expect(active===0)
 $('play').click();expect(playing);$('play').click();expect(!playing)
 $('time').value=2450;$('time').dispatchEvent(new Event('input'));expect(target[0]===60)
 $('zoom').value=3;$('zoom').dispatchEvent(new Event('change'));expect(view.width===288)
 $('bg').click();expect($('stage').classList.contains('dark'))
 const b=view.getBoundingClientRect()
 grab=7;drag({pointerId:7,clientX:b.left+b.width*.5,clientY:b.top+b.height*.5});expect(target[0]===31.5&&target[1]===55.5)
 document.body.dataset.smoke='pass'
 }catch(e){document.body.dataset.smoke=String(e)}
 </script>`
 const file=path.join(tmp,'check.html')
 fs.writeFileSync(file,html.replace('</html>',test+'</html>'))
 const out=spawnSync(chrome,['--headless','--noerrdialogs','--disable-extensions','--disable-gpu','--no-first-run','--disable-background-networking','--no-default-browser-check','--user-data-dir='+tmp,'--dump-dom',pathToFileURL(file).href],{timeout:20000,windowsHide:true,encoding:'utf8'})
 if(!out.stdout?.includes('data-smoke="pass"'))throw Error(out.error||out.stdout?.match(/<body[^>]*>/)?.[0]||out.stderr?.slice(-300))
 console.log('Chrome controls OK')
}finally{
 if(path.dirname(tmp)===os.tmpdir()&&path.basename(tmp).startsWith('yellowboot-m1-'))fs.rmSync(tmp,{recursive:true,force:true,maxRetries:5})
}
