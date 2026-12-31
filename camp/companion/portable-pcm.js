// Shared by the two existing standalone HTML exports. Keep the embedded
// timetable inert. Only app-created elements and text enter the document.
function portablePcm(pack,host,format,localFiles=false){
 if(!pack)return ()=>{}
 const node=(tag,text='')=>{const el=document.createElement(tag);el.textContent=text;return el}
 function fold(title,body){
  const el=node('details')
  el.append(node('summary',title),body)
  return el
 }
 function link(label,url){
  const el=node('a',label)
  el.href=url;el.target='_blank';el.rel='noreferrer'
  return el
 }
 const style=node('style',`
 .pcmBook{overflow-wrap:anywhere;line-height:1.55;margin:10px 0}
 .pcmBook details{margin:10px 0;padding:6px;border:1px solid #9199a455;border-radius:8px}
 .pcmBook summary{font-weight:bold;cursor:pointer}
 .pcmBook p{white-space:pre-wrap}
 .pcmBook img{width:100%;max-width:530px;background:white}
 .pcmBook a{display:inline-block;color:inherit;padding:6px}
 .pcmBook input,.pcmBook select{box-sizing:border-box;padding:9px;width:100%;min-width:0;font:inherit}
 `)
 document.head.append(style)
 function question(q){
  const body=node('div')
  body.append(node('small',q.subject+' · '+q.chapter+' · '+q.marks+(q.marks===1?' mark · ':' marks · ')+q.session+' · '+q.meta),
   node('p',q.note),node('p',q.prompt))
  const solution=node('div')
  solution.append(node('p',q.answer))
  if(q.plot){
   const plot=node('img')
   plot.alt=q.topic;plot.src='data:image/png;base64,'+q.plot
   solution.append(plot)
  }
  if(q.retry)solution.append(node('p','If missed · '+q.retry))
  if(localFiles){
   body.append(link('Question p. '+q.qPage,'PCM-300.pdf#page='+q.qPage))
   solution.append(link('Key p. '+q.keyPage,'PCM-300.pdf#page='+q.keyPage))
  }
  body.append(fold('Check after attempting · '+q.code,solution))
  return fold(q.code+' · '+q.topic+' · '+q.priority,body)
 }
 const guide=g=>{
  const body=node('div')
  body.append(node('p',g.body))
  if(g.check)body.append(fold('Check after attempting',node('p',g.check)))
  return fold(g.title,body)
 }
 const book=node('div'),results=node('div'),library=node('div'),search=node('input'),priority=node('select')
 book.className='pcmBook'
 search.type='search';search.placeholder='Search ID, chapter, subject or topic'
 search.setAttribute('aria-label','Search PCM')
 priority.setAttribute('aria-label','Priority')
 for(const name of ['All priorities','Essential','Optional','Deferred'])priority.add(new Option(name,name))
 function update(){
  results.replaceChildren()
  const term=search.value.trim().toLowerCase()
  for(const q of pack.bank){
   if(priority.selectedIndex&&priority.value!==q.priority)continue
   if(/^[pcm]\d+$/.test(term)?q.code.toLowerCase()!==term:
     ![q.subject,q.code,q.chapter,q.topic,q.prompt].join(' ').toLowerCase().includes(term))continue
   results.append(question(q))
  }
 }
 search.oninput=priority.onchange=update
 library.append(search,priority,results)
 const bank=fold('PCM 300 · questions and worked solutions',library)
 bank.ontoggle=()=>{if(bank.open&&!results.children.length)update()}
 const guides=node('div'),papers=node('div')
 for(const g of [...pack.starters,...pack.guide])guides.append(guide(g))
 function paper(p,phase){
  const row=node('div',p.subject+' · ')
  for(const [key,label] of [['paper','Paper'],['scheme','Scheme'],['syllabus','Syllabus']]){
   if(phase==='Mock'&&key!=='paper'||phase==='Mark'&&key!=='scheme')continue
   const url=p[key]
   if(!/^https:\/\/cbseacademic\.nic\.in\/web_material\/[\w./%-]+\.pdf$/.test(url))continue
   row.append(link(label,localFiles&&key!=='syllabus'?'Mocks/'+url.split('/').pop():url))
  }
  return row
 }
 for(const p of pack.papers)papers.append(paper(p))
 if(localFiles)for(const name of ['Preboard-plan.pdf','Study-tracker.xlsx','PCM-300.pdf','Physics-Practice.pdf','Chemistry-Practice.pdf','Maths-Practice.pdf'])papers.append(link(name,name))
 book.append(bank,fold('Methods, diagnostics and review',guides),fold('Papers and resources',papers))
 host.before(book)
 return (parent,b)=>{
  const tools=node('div')
  tools.className='pcmBook'
  tools.append(node('p',b.task))
  if(b.steps.length)tools.append(fold(b.credit+' active minutes · pacing',node('p',b.steps.map(s=>format(s.start)+'–'+format(s.end)+'  '+s.label).join('\n'))))
  pack.starters.forEach((item,i)=>{
   if(item.blockId?item.blockId===b.id:i===0?b.questions.includes('P61'):b.phase==='Split')tools.append(guide(item))
  })
  if(['Mock','Mark'].includes(b.phase))for(const p of pack.papers)if(p.subject.startsWith(b.subject==='Maths'?'Mathematics':b.subject))tools.append(paper(p,b.phase))
  for(const code of [...b.questions,...b.extras])tools.append(question(pack.bank.find(q=>q.code===code)))
  parent.append(tools)
 }
}
