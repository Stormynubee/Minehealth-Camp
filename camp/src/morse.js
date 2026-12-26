const abc = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789'
const alphabet = '.- -... -.-. -.. . ..-. --. .... .. .--- -.- .-.. -- -. --- .--. --.- .-. ... - ..- ...- .-- -..- -.-- --.. ----- .---- ..--- ...-- ....- ..... -.... --... ---.. ----.'.split(' ')
const signs = Object.fromEntries(Array.from(abc, (v,i)=>[v,alphabet[i]]))
Object.assign(signs,{'.':'.-.-.-',',':'--..--','?':'..--..',"'":'.----.','!':'-.-.--','/':'-..-.','(':'-.--.',')':'-.--.-',':':'---...','-':'-....-','=':'-...-','+':'.-.-.','@':'.--.-.','"':'.-..-.','&':'.-...','_':'..--.-'})
const letters = Object.fromEntries(Object.entries(signs).map(([k,v])=>[v,k]))
// A single 8-dot escape followed by seven Morse digits carries a Unicode code point.
export function encode(text){
 return Array.from(text, ch=>{
   if(ch===' ')return '/'
   const symbol=signs[ch.replace(/[a-z]/,v=>v.toUpperCase())]
   if(symbol)return symbol
   return '........ '+Array.from(String(ch.codePointAt(0)).padStart(7,'0'),d=>signs[d]).join(' ')
 }).join(' ')
}
export function decode(code){
 const parts=code.split(' ')
 let out=''
 for(let i=0;i<parts.length;i++){
  const s=parts[i]
  if(s==='........'){
    const digits=parts.slice(i+1,i+8).map(d=>letters[d]).join('')
    out+=/^\d{7}$/.test(digits)&&Number(digits)<=0x10ffff?String.fromCodePoint(+digits):'�'
    i+=7
  }else out+=s==='/'?' ':(letters[s]||'�')
 }
 return out
}
