// Prepare personal packages outside the Community checkout. Run from the repo root.
const fs = require('node:fs'), path = require('node:path'), crypto = require('node:crypto')
const [mode,stage,dest,number] = process.argv.slice(2)
const version = Number(number)
if (!Number.isSafeInteger(version) || version<30710 || version>2100000000) throw Error('Invalid revision')
const {pem,key} = JSON.parse(fs.readFileSync(path.join(require('node:os').homedir(),'.local/share/minehealth-updates/signing.json')))
const pub = crypto.createPublicKey(pem)
const {n,e} = pub.export({format:'jwk'})
const base64 = s => Buffer.from(s,'base64url').toString('base64')
const xml = '<RSAKeyValue><Modulus>'+base64(n)+'</Modulus><Exponent>'+base64(e)+'</Exponent></RSAKeyValue>'
const spki = pub.export({format:'der',type:'spki'}).toString('base64')
const aes = crypto.createHmac('sha256',Buffer.from(key,'base64')).update('camp-native-1').digest()
const pc = path.join(dest,'pc/camp'), mobile = path.join(dest,'mobile/camp')
function edit(file,...pairs) {
  let data = fs.readFileSync(file,'utf8')
  for (const [from,to] of pairs) {
    if (!data.includes(from)) throw Error('Unexpected input '+file)
    data = data.replace(from,()=>to)
  }
  fs.writeFileSync(file,data)
}
function template(dir,file,channel) {
  const data = fs.readFileSync(path.join(__dirname,file),'utf8')
  fs.writeFileSync(path.join(dir,file),data.replaceAll('@VERSION@',number).replaceAll('@CHANNEL@',channel)
    .replaceAll('@XML@',xml).replaceAll('@SPKI@',spki).replaceAll('@KEY@',aes.toString('base64')))
}
function copy(from,to) { fs.cpSync(from,to,{recursive:true,errorOnExist:true,force:false}) }
if (mode==='prepare') {
  const source = require('node:child_process').execFileSync('python3',
    [path.join(__dirname,'../release_source.py'),stage],{encoding:'utf8'})
  if (fs.existsSync(pc)||fs.existsSync(mobile)) throw Error('Use a fresh destination')
  for (const dir of ['windows','companion','tests']) copy('camp/'+dir,pc+'/'+dir)
  copy(stage+'/src/call.js',pc+'/src/call.js')
  copy(stage+'/src/skyArt.json',pc+'/src/skyArt.json')
  copy(stage+'/src/plan.json',pc+'/src/plan.json')
  copy(stage+'/src/moonPacks.json',pc+'/src/moonPacks.json')
  copy(stage+'/src/breatheScene.js',pc+'/src/breatheScene.js')
  copy(stage+'/web',pc+'/web')
  copy(stage+'/androidbuild/web',mobile+'/web')
  copy(stage+'/androidbuild/android',mobile+'/android')
  template(pc+'/windows','NativeUpdate.cs','windows')
  template(pc+'/companion','NativeUpdate.cs','miso')
  edit(pc+'/windows/App.cs',['Test=args.Contains("--check");','Test=args.Contains("--check");\n if(!Test && NativeUpdate.Start(false))return 0;'])
  edit(pc+'/windows/App.cs',['case "internet-code":','case "companion-version":Emit(new{type="companion-version",current=NativeUpdate.CompanionVersion()});break;\n case "native-check":NativeUpdate.Manual();break;\n case "native-status":Emit(new{type="native-status",status=NativeUpdate.Status()});break;\n case "internet-code":'])
  edit(pc+'/windows/build.ps1',['/target:winexe','/define:CAMP_UPDATES /target:winexe'],['windows\\App.cs','windows\\NativeUpdate.cs windows\\App.cs'])
  edit(pc+'/companion/Desktop.cs',['bool single;','if(NativeUpdate.Start(args.Contains("--signin")))return 0;\n  bool single;'])
  edit(pc+'/companion/build.ps1',["'/t:winexe'","'/define:CAMP_UPDATES','/t:winexe'"],[' Engine.cs UI.cs',' NativeUpdate.cs Engine.cs UI.cs'])
  for (const name of ['emoji.png','emoji.txt','emoji-LICENSE.txt','meow1.wav','meow-LICENSE.txt'])
    copy('camp/companion/res/'+name,mobile+'/web/'+name)
  for(const name of Object.values(require(path.resolve(stage,'src/moonPacks.json'))).flat()){
    const file='pack-'+name.toLowerCase()
    copy('camp/companion/res/packs/'+file,mobile+'/web/'+file)
  }
  const dir=mobile+'/android'
  for (const file of ['NativeFeed.java','NativeUpdate.java']) template(dir,file,'android')
  edit(dir+'/AndroidManifest.xml',['org.minehealth.community','org.minehealth.bosstrail'],['30703',number],
    ['3.7.3','3.7.'+(version-30700)+'-bosstrail'],['android:label="Minehealth"','android:label="Minehealth Boss Trail"'],
    ['<application ', '<uses-permission android:name="android.permission.REQUEST_INSTALL_PACKAGES"/>\n<uses-permission android:name="android.permission.UPDATE_PACKAGES_WITHOUT_USER_ACTION"/>\n<application '],
    ['</application>', '<receiver android:name="org.minehealth.camp.NativeUpdate" android:exported="false"><intent-filter><action android:name="android.intent.action.MY_PACKAGE_REPLACED"/></intent-filter></receiver>\n</application>'])
  edit(dir+'/Camp.java',[' protected void onResume()', ' public void onWindowFocusChanged(boolean focused){super.onWindowFocusChanged(focused);if(focused)NativeUpdate.resume(this);}\n protected void onResume()'])
  edit(dir+'/Camp.java',['case "pair-check":',`case "native-check":NativeUpdate.manual(this,false,0);event("native-status",NativeUpdate.status(this));break;
 case "native-apply":NativeUpdate.apply(this,m.optInt("target"));break;
 case "native-install":NativeUpdate.manual(this,true,m.optInt("target"));event("native-status",NativeUpdate.status(this));break;
 case "native-status":event("native-status",NativeUpdate.status(this));break;
 case "pair-check":`])
  edit(dir+'/build.ps1',['android/Camp.java','android/NativeFeed.java android/NativeUpdate.java android/Camp.java'])
  fs.writeFileSync(path.join(dest,'source.sha'),source,{flag:'wx'})
} else if (['pack','pack-android','pack-windows','pack-miso','pack-desktop'].includes(mode)) {
  const feed=path.join(dest,'feed')
  fs.mkdirSync(feed)
  const hash = data => crypto.createHash('sha256').update(data).digest('hex')
  for (const [channel,file] of Object.entries({windows:'pc/artifacts/Minehealth-3.7.1.exe',miso:'pc/artifacts/Miso-3.7.0.exe',android:'mobile/artifacts/Minehealth-Community-3.7.3.apk'})) {
    if (mode!=='pack' && mode!=='pack-'+channel && !(mode==='pack-desktop' && channel!=='android')) continue
    const raw=fs.readFileSync(path.join(dest,file))
    if (raw.length>=(channel==='android'?32:64)*1024*1024-32) throw Error('Package exceeds download limit')
    const iv=crypto.randomBytes(16)
    const cipher=crypto.createCipheriv('aes-256-cbc',aes,iv)
    const data=Buffer.concat([iv,cipher.update(raw),cipher.final()])
    const fields=[number,hash(data),hash(raw)].join('\n')
    const signature=crypto.sign('sha256',Buffer.from('camp-native-1\n'+channel+'\n'+fields),pem)
    fs.writeFileSync(path.join(feed,'native-'+channel+'.txt'),fields+'\n'+signature.toString('base64'))
    fs.writeFileSync(path.join(feed,'native-'+channel+'.bin'),data)
  }
} else throw Error('Expected prepare or pack')
