// Only run on the release machine, against freshly staged, configured builds.
const fs = require('node:fs')
const path = require('node:path')
const crypto = require('node:crypto')
const home = path.join(require('node:os').homedir(), '.local/share/minehealth-updates')
const keyfile = path.join(home, 'signing.json')
const [action, stage, number] = process.argv.slice(2)
if (action === 'init') {
  fs.mkdirSync(home, {recursive:true, mode:0o700})
  const {privateKey} = crypto.generateKeyPairSync('rsa', {modulusLength:3072})
  fs.writeFileSync(keyfile, JSON.stringify({
    pem:privateKey.export({type:'pkcs8',format:'pem'}),
    key:crypto.randomBytes(32).toString('base64')
  }), {mode:0o600,flag:'wx'})
  process.exit()
}
const revision = Number(number)
if (action !== 'pack' || !Number.isSafeInteger(revision) || revision < 1)
  throw Error('Usage: node release.cjs pack STAGING_DIRECTORY REVISION')
const {pem,key} = JSON.parse(fs.readFileSync(keyfile))
const publicKey = crypto.createPublicKey(pem).export({type:'spki',format:'der'}).toString('base64')
const base = 'https://raw.githubusercontent.com/Stormynubee/Minehealth-Camp/camp-updates/'
const out = path.join(stage,'feed')
fs.mkdirSync(out)
for (const platform of ['android','windows']) {
  const dir = path.join(stage,platform==='android'?'androidbuild':'','web')
  const read = file => fs.readFileSync(path.join(dir,file))
  const index = read('index.html').toString()
  if (!index.includes('src="./app.js"') || !index.includes("script-src 'self';")) throw Error('Unexpected shell')
  const loader = fs.readFileSync(path.join(__dirname,'loader.js'),'utf8')
  const config = {platform,revision,base,key,publicKey}
  fs.writeFileSync(path.join(dir,'updates.js'),loader.replace('/* CONFIG */ null',JSON.stringify(config)))
  fs.writeFileSync(path.join(dir,'index.html'),index.replace('src="./app.js"','src="./updates.js"')
    .replace("script-src 'self';","script-src 'self' blob:;"))
  const iv = crypto.randomBytes(12)
  const cipher = crypto.createCipheriv('aes-256-gcm',Buffer.from(key,'base64'),iv)
  const bytes = Buffer.concat([iv,cipher.update(read('app.js')),cipher.final(),cipher.getAuthTag()])
  if (bytes.length > 8*1024*1024) throw Error('Update exceeds client limit')
  const digest = crypto.createHash('sha256').update(bytes).digest('hex')
  const message = JSON.stringify(['camp-v1',platform,revision,digest])
  const signature = crypto.sign('sha256',Buffer.from(message),{
    key:pem,padding:crypto.constants.RSA_PKCS1_PSS_PADDING,saltLength:32
  }).toString('base64')
  fs.writeFileSync(path.join(out,platform+'.bin'),bytes)
  fs.writeFileSync(path.join(out,platform+'.json'),JSON.stringify({revision,digest,signature})+'\n')
}
