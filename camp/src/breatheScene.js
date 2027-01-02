// The landscape is painted once per size. Only the moon, stars and their light
// on the lake need to be redrawn during the minute.
const TAU = 2 * Math.PI
const clamp = (x, low, high) => Math.max(low, Math.min(x, high))

function brush(c) {
  function path(d, color, width = 0) {
    const p = new Path2D(d)
    if (width) {
      c.lineWidth = width
      c.strokeStyle = color
      c.stroke(p)
    } else {
      c.fillStyle = color
      c.fill(p)
    }
  }
  function oval(x, y, rx, ry, color, angle = 0) {
    c.fillStyle = color
    c.beginPath()
    c.ellipse(x, y, rx, ry, angle, 0, TAU)
    c.fill()
  }
  function gradient(g, stops) {
    stops.forEach(([p, color]) => g.addColorStop(p, color))
    return g
  }
  function wash(y, end, ...stops) {
    return gradient(c.createLinearGradient(0, y, 0, end), stops)
  }
  function light(x, y, rx, ry, color, strength) {
    c.save()
    c.translate(x, y)
    c.scale(rx, ry)
    const g = c.createRadialGradient(0, 0, 0, 0, 0, 1)
    g.addColorStop(0, color)
    g.addColorStop(.52, color+'63')
    g.addColorStop(1, color+'00')
    c.globalAlpha *= strength
    c.fillStyle = g
    c.fillRect(-1, -1, 2, 2)
    c.restore()
  }
  function glint(x, y, r, color) {
    c.save()
    c.translate(x, y)
    c.scale(r, r)
    path('M0 -1 Q.04 -.1 .76 0 Q.04 .08 0 1 Q-.05 .08 -.76 0 Q-.05 -.1 0 -1', color)
    c.restore()
  }
  c.lineJoin = c.lineCap = 'round'
  return {path, oval, wash, light, glint}
}

function randomStream(seed) {
  return () => {
    seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0
    return seed / 4294967296
  }
}

// Local coordinates run from the scarf to the tip of the ears and paws.
// Mirror the smaller cat so the two lean in, their tails curled outwards.
function cat(c, x, y, scale, ginger) {
  c.save()
  c.translate(x, y)
  c.scale(ginger ? scale : -scale, scale)
  const {path, oval, wash} = brush(c)
  const fur = ginger ? '#ef924c' : '#9ca6cb'
  const stripe = ginger ? '#af4637' : '#555786'
  const shade = ginger ? '#74324a' : '#343759'
  const rim = ginger ? '#ffe0a0' : '#fff1cf'
  const scarf = ginger ? '#2ab6af' : '#e66576'
  const trim = ginger ? '#a1f7db' : '#ffceaa'
  const fold = ginger ? '#116572' : '#89395d'
  const coat = wash(-39, 48, [0,rim],[.23,fur],[.6,fur],[1,shade])
  const tail = 'M-6 41 C-24 42 -32 51 -49 45 C-65 40 -61 27 -54 29'
  path(tail, '#1c183d', 13)
  path(tail, wash(27, 52, [0,rim],[.4,fur],[1,shade]), 10)
  path('M-34 42 Q-37 46 -36 52 L-41 51 Q-42 46 -39 41 M-46 40 Q-51 43 -51 49 L-55 47 Q-55 42 -50 38', stripe)
  path('M-59 37 Q-60 31 -54 29', '#ffebd0', 9)
  path('M-62 32 Q-60 24 -53 25', rim, 1.8)

  const back = 'M-15 0 C-15 13 -34 26 -24 40 C-18 48 15 47 22 41 Q30 34 23 19 L25 20 Q20 15 17 3Z'
  path(back,'#201a40',3)
  path(back, coat)
  path('M-17 7 Q-22 17 -23 18 L-19 17 Q-30 32 -21 41 Q-28 31 -13 19Z',rim)
  path('M-18 16 Q-4 21 2 17 Q-6 25 -21 22 M-23 26 Q-14 29 -5 27 Q-12 34 -25 32 M24 24 Q17 27 13 27 Q19 31 25 30', stripe)
  path('M-18 37 Q-5 44 12 40 Q4 47 -10 44Z',shade)
  path('M-21 4 Q-26 15 -35 17 L-33 21 L-35 25 Q-24 23 -17 12',fold,3)
  path('M-21 4 Q-26 15 -35 17 L-33 21 L-35 25 Q-24 23 -17 12',scarf)
  path('M-30 16 L-28 22',trim,2)
  path('M-20 0 Q-1 7 20 0 L21 8 Q1 16 -19 11 Q-23 7 -20 0', fold, 3)
  path('M-20 0 Q-1 7 20 0 L21 8 Q1 15 -19 10 Q-23 7 -20 0', scarf)
  path('M-18 7 Q-1 12 18 6',trim,1.5)
  c.rotate(ginger ? .09 : .23)
  const head = 'M-23 -10 Q-25 -20 -21 -38 Q-20 -42 -17 -40 Q-10 -36 -6 -30 Q2 -32 10 -30 Q19 -40 24 -39 Q27 -30 25 -16 L27 -9 L25 -10 Q26 -6 29 -4 L25 -4 C22 6 -10 10 -24 0 L-28 -2 L-24 -4 L-28 -5Z'
  path(head, '#1e1a3a', 3)
  path(head, coat)
  path('M-23 -17 Q-20 -25 -13 -27 L-19 -36Z M17 -28 Q22 -25 25 -19 L23 -36Z', stripe)
  path('M-11 -28 Q-9 -20 -3 -17 Q-5 -24 -4 -30 M0 -30 Q0 -21 5 -15 Q4 -25 7 -30 M10 -29 Q9 -23 12 -21 L15 -28 M-23 -15 Q-17 -16 -12 -12 L-24 -11 M-23 -8 Q-16 -10 -11 -7 L-23 -5', stripe)
  path('M-22 -3 Q-21 -35 10 -29 Q22 -21 22 -8 Q17 -17 7 -13 C-3 -8 -3 -1 -15 0Z', ginger ? '#ffca6626' : '#cfdfff32')
  path('M-23 -13 Q-23 -30 -20 -39 Q-16 -39 -7 -29 Q3 -32 11 -29 Q19 -38 24 -38 L25 -26',rim,2.2)
  path('M-25 -7 L-31 -9 M-25 -5 L-32 -4',rim,1)
  c.restore()
}

function paintLake(c, layout) {
  const {w,h,x,moon,horizon,wide,r,foot,unit} = layout
  const {path, oval, wash, light, glint} = brush(c)
  const random = randomStream(784)
  const between = (a,b) => a + (b-a)*random()
  const pick = list => list[Math.floor(random()*list.length)]
  const u = unit
  const side = Math.min(x, w-x)
  const stars = []
  c.fillStyle = wash(0,horizon,[0,'#0a1031'],[.38,'#1e2859'],[.635,'#425397'],
    [.80,'#946fb0'],[.925,'#f8999b'],[1,'#ffd99e'])
  c.fillRect(0,0,w,horizon+2)
  light(x, horizon, 265*u, 150*u, '#ffce98', .63)
  light(x, moon, r*3.5, r*3.5, '#ffb276', .28)
  for (let i=0;i<w*h/1250;i++) {
    const sx = random()*w, sy = random()*horizon*.87
    const dx = Math.abs(sx-x)
    if(wide && sx<w*.5) continue
    if ((!wide && dx < Math.min(w*.45,176*u) && sy < moon-r*1.35) || Math.hypot(dx,sy-moon)<1.52*r) continue
    const size = between(.3,1.12)*Math.sqrt(u)
    c.globalAlpha = between(.38,1)
    oval(sx,sy,size,size,pick(['#fff1d3','#c2e6ff','#fff']))
    if (i%11===0) stars.push([sx,sy,between(2.8,5)*u])
  }
  c.globalAlpha = 1
  // Keep the sky behind text quiet, with a small constellation above it.
  if (!wide) {
    const dust = randomStream(73)
    for (let i=0;i<29;i++) {
      const px = x + (dust()-.5)*Math.min(w*.57,285)
      const py = dust()*h*.065
      const size = (.3+dust()*.64)*u
      oval(px,py,size,size,'#bfc9f79e')
    }
    if(w>355) stars.push([x+w*.137,h*.047,3.7*u])
  }
  for (const [dx,dy,size] of [[-.69,-.84,6],[.60,-.18,4],[-.48,.31,3],[.78,-1.47,5],[-.8,-2.55,4]]) {
    if(Math.abs(dx*side)>1.46*r && moon+dy*r>h*.205) stars.push([x+dx*side, moon+dy*r, size*u])
  }
  // Long, soft banks with just a little sunlight still on the underside.
  for (const dir of [-1,1]) {
    c.save()
    c.translate(x + dir*side,moon)
    c.scale(-dir*u,u)
    for (let i=0;i<7;i++) {
      const length = between(.24,.78)*side/u
      const y = between(-.56,1.38)*r/u
      const top = 4 + random()*10
      c.save()
      c.translate(0,y)
      c.scale(length/130,top/12)
      path('M-150 8 L-20 -3 Q3 -12 24 -6 Q38 -10 48 -2 Q65 -4 73 2 Q89 6 130 6 Q98 9 59 8 L80 10 L-150 12', '#b5a5ee38')
      path('M-30 11 Q60 8 119 7 Q83 9 96 10 L21 11 L50 12 L-35 13Z', '#ffcfb766')
      c.restore()
    }
    c.restore()
  }

  // Broken ridgelines with a moon-facing edge and nested pine silhouettes.
  function pine(px,py,height,color) {
    const width = height*between(.12,.23)
    let d = 'M0 0'
    for(let i=1;i<=9;i++){
      const tip = width*i/9*between(.72,1.12)
      d += 'L'+tip+' '+(height*i/10)+'l'+(-tip*.56)+' '+(-height*.022)
    }
    d += 'L0 '+height
    for(let i=9;i>0;i--){
      const tip = width*i/9*between(.66,1.08)
      d += 'L'+(-tip)+' '+(height*i/10)+'l'+(tip*.55)+' '+(-height*.025)
    }
    c.save()
    c.translate(px,py-height)
    path(d,color)
    c.restore()
  }
  function ridge(points, roughness, color, snow) {
    const vertices = []
    function split(a,b,y,z) {
      if (b-a < 4*u) { vertices.push([a,y]); return }
      const mid = (a+b)/2
      const level = (y+z)/2 + between(-1,1)*roughness*Math.pow((b-a)/u,.69)*u
      split(a,mid,y,level)
      split(mid,b,level,z)
    }
    for(let i=1;i<points.length;i++){
      const [a,y] = points[i-1], [b,z] = points[i]
      split(x+a*side,x+b*side,horizon+y*r,horizon+z*r)
    }
    vertices.push([w,horizon],[0,horizon])
    path('M'+vertices.join('L'),color)
    if (snow) {
      for(let i=1;i<vertices.length-2;i++){
        const [a,y] = vertices[i-1], [b,z] = vertices[i]
        if ((a<x) !== (z>y) || y>horizon-.27*r) continue
        const length = between(2,19)*u
        const tip = a + (a<x?-1:1)*length*between(.26,1.6)
        path('M'+[a,y]+'L'+[b,z]+'L'+[tip,y+length]+'L'+[(tip+a)/2,y+.29*length],snow)
      }
    }
  }
  ridge([[-3,0],[-1,-1.7],[-.47,-.75],[-.3,-.83],[.03,-.31],[.4,-.81],[.54,-.73],[1,-1.65],[2,0]],.43,'#816ba2','#fdbfa387')
  ridge([[-3,0],[-1,-1.19],[-.85,-1.03],[-.71,-1.28],[-.54,-.82],[-.39,-.75],[-.16,-.21],[.12,-.17],[.53,-.9],[.67,-1.27],[.82,-1.1],[1,-1.4],[2,0]],.43,
    wash(horizon-1.2*r,horizon,[0,'#39468a'],[1,'#7461a0']),'#f5b4bc8c')
  for (let j=0;j<3;j++) {
    const color = ['#484586','#272e65','#131e49'][j]
    for (const dir of [-1,1]) {
      const offset = (.05+j*.16+(dir>0?.045:0))*side
      const base = horizon + j*u*2
      for (let i=offset;i<Math.max(x,w-x)+6;i+=u*1.8){
        const distance = (i-offset)/side
        const rise = r*distance*(.72+.13*Math.sin(i/u*.05+j*2)+.07*Math.cos(i/u*.09))
        const top = base-rise
        const px = x+dir*i
        c.fillStyle = color
        c.fillRect(px-1.5*u,top,3*u,rise+2)
        pine(px,top+3*u,between(.34,1.45)*(j+1)*(3+distance*10)*u,color)
      }
    }
  }

  // Mirror a strip of the shore, breaking up the reflection in narrow ripples.
  const shore = Math.round(horizon+5*u)
  const depth = foot-shore
  const water = document.createElement('canvas')
  water.width = c.canvas.width
  water.height = Math.ceil(depth*layout.dpr)
  const reflection = water.getContext('2d')
  reflection.translate(0,water.height)
  reflection.scale(1,-1)
  reflection.drawImage(c.canvas,0,0,c.canvas.width,shore*layout.dpr,0,0,water.width,water.height)
  c.fillStyle = wash(shore,foot,[0,'#d188a6'],[.15,'#675896'],[.48,'#34467f'],[1,'#0c1a40'])
  c.fillRect(0,shore,w,h-shore)
  c.globalAlpha = .43
  for(let y=0;y<water.height;y+=2) {
    c.drawImage(water,0,y,water.width,2,between(-2,2)*u,shore+y/layout.dpr,w,2.1/layout.dpr)
  }
  c.globalAlpha = 1
  c.save()
  c.beginPath()
  c.rect(0,shore,w,depth)
  c.clip()
  light(x,shore,side*.72,depth*.95,'#ffa070',.64)
  light(x,shore,24*u,depth,'#fff8bb',.57)
  for(let i=0;i<820;i++){
    const t = random(), px = random()*w, py = shore+t*depth
    const width = (2+t*30)*random()*u
    oval(px,py,width,between(.3,.92)*u, pick(['#8bbfff38','#eeabdb42','#1219514a']))
  }
  c.restore()
  const ripples = []
  for(let i=0;i<155;i++){
    const t = random()**1.5
    const px = x + (random()-random())*(15+t*72)*u, py = shore+t*depth
    const width = between(1,16)*u*(.45+t)
    c.globalAlpha = between(.4,1)
    oval(px,py,width,between(.35,1.35)*u,pick(['#ffc988','#fff6b8','#ffe3ad','#ffb688']))
    if (i%4===0 && py < foot-103*u) ripples.push([px,py,width])
  }
  c.globalAlpha=1
  // A distant lamp in the window, and a second light below it.
  c.save()
  c.translate(x+side*.63,shore)
  c.scale(u,u)
  path('M-24 0 L-21 -12 L-5 -22 L17 -13 L19 0Z','#392344')
  path('M-27 -11 L-12 -25 H9 L23 -11 H-7 L-12 -17 L-20 -10Z','#111638')
  path('M-27 -11 L-12 -25 H8 M-12 -25 L-2 -12','#d18a80',1.1)
  path('M-17 -8 h7 v6 h-7 M0 -8 h5 v5 H0 M8 -8 h5 v5 H8 M-14 -17 h3 v4 h-3','#ffdda0')
  light(-12,-6,17,16,'#ff9023',.62)
  light(7,-5,17,12,'#ff9023',.59)
  path('M-13 -9 V-1 M-18 -6 H-9 M-28 0 H24','#442540',1)
  for (let i=0;i<24;i++) {
    oval(pick([-13,5])+between(-4,4),between(1,24),between(1,6),.6,'#ffab6777')
  }
  c.restore()

  // Foreground pines, dock planks, reeds and small moonlit flowers.
  const dock = foot-30*u
  for (const dir of [-1,1]) {
    for(let j=0;j<15;j++){
      const px = x+dir*(side*between(.77,1.22)+7*u)
      const height = (Math.abs(px-x)/side-.75)*between(.43,1.06)*h
      pine(px,shore+14*u,height,'#10183b')
    }
    c.save()
    c.translate(x+dir*side, shore)
    c.scale(-dir*u, u)
    path('M-54 24 V-12 L29 3 L49 8 L41 10 L63 15 L53 17 L70 21 L15 23Z','#10183b')
    path('M-10 23 H61 M24 25 H73 M2 28 H32 M44 30 H57','#384374',1.3)
    c.restore()
  }
  c.fillStyle = '#0d102c'
  c.fillRect(0,dock,w,h-dock)
  let board = dock
  for(let i=0;i<9;i++){
    const size=(8+i*4)*u
    c.fillStyle=wash(board,board+size,[0,'#86536a'],[.18,'#493251'],[1,'#231d41'])
    c.fillRect(x-177*u,board,354*u,size)
    for(let j=0;j<28;j++){
      oval(x+between(-167,167)*u,board+size*random(),between(4,35)*u,.7*u,pick(['#120f2e60','#ed927637']))
    }
    board+=size+1.6*u
  }
  light(x,dock,134*u,66*u,'#ff9c5d',.42)
  oval(x,foot+4*u,100*u,11*u,'#090c25c7')
  for (const dir of [-1,1]){
    c.save()
    c.translate(x,foot)
    c.scale(u*dir,u)
    path('M88 57 Q97 -40 141 -50 L210 -84 L660 -135 V430 H64Z','#0e1634')
    for(let i=0;i<240;i++){
      const bx = between(100,Math.max(234,side/u+45))
      const by = between(-Math.min(67,(bx-82)*.54),55)
      const len = between(7,42), angle = between(-1.2,1.2)
      const color = pick(['#161843','#172a53','#305175','#2a4269','#326075','#273163'])
      c.save()
      c.translate(bx,by)
      c.rotate(angle)
      path('M0 0 Q-8 -8 -3 '+(-len)+' Q4 -12 0 0',color)
      c.restore()
      if (i%7===1) {
        const ex=bx+Math.sin(angle)*len, ey=by-Math.cos(angle)*len
        path('M'+[bx,by]+'Q'+[bx,ey,ex,ey],'#6576a0',1)
        const petal = pick(['#e5a5b6','#ffba73','#a49cf8','#9985ea'])
        for(let j=0;j<5;j++){
          oval(ex+2.5*Math.sin(j*1.256),ey+2.5*Math.cos(j*1.256),1.8,2.6,petal,-j*1.256)
        }
        oval(ex,ey,1.45,1.45,'#ffe89b')
      }
    }
    for(let j=0;j<17;j++) {
      const px=between(83,260), py=between(-120,6)
      light(px,py,8,8,'#ffbd54',.48)
      oval(px,py,1.18,1.18,'#ffe5a0')
    }
    c.restore()
  }
  cat(c,x-29*u,foot-49*u,1.12*u,true)
  cat(c,x+27*u,foot-41*u,.94*u,false)
  if (wide) {
    const shade=c.createLinearGradient(0,0,w*.62,0)
    shade.addColorStop(0,'#090e2afc')
    shade.addColorStop(.57,'#0e1532ef')
    shade.addColorStop(1,'#11163700')
    c.fillStyle=shade
    c.fillRect(0,0,w,h)
  } else {
    c.fillStyle=wash(foot-8*u,h,[0,'#0c102b00'],[.31,'#0b102adf'],[.7,'#0b102b'],[1,'#0a0e24'])
    c.fillRect(0,foot-8*u,w,h-foot+8*u)
  }
  return {stars,ripples}
}

function paintLight(c,layout,details,progress,seconds) {
  const {w,h,x,moon,r,unit} = layout
  const {oval,wash,light,glint} = brush(c)
  c.clearRect(0,0,w,h)
  details.stars.forEach(([px,py,size],i)=>{
    if(py<64 && (px<180 || px>w-68)) return
    c.globalAlpha=.71+.26*Math.sin(i*3+seconds*.96)
    glint(px,py,size,'#fff3d6')
  })
  details.ripples.forEach(([px,py,size],i)=>{
    c.globalAlpha=.39+.34*Math.sin(i+seconds*1.25)
    oval(px+Math.sin(i+seconds*.6)*unit*3,py,size,.8*unit,'#ffffcc')
  })
  c.globalAlpha=1
  c.save()
  c.translate(x,moon)
  c.scale(r,r)
  const radius=.78+.22*progress
  const orbit=1.09+.26*progress
  light(0,0,2.25,2.25,'#ffbd7a',.56+progress*.28)
  light(0,0,radius*1.5,radius*1.5,'#fff6ac',.96)
  oval(0,0,orbit,orbit,'#ffda9330')
  for(const distance of [orbit,orbit+.115]) {
    c.strokeStyle=distance===orbit?'#fff3c7c4':'#ffebbb66'
    c.lineWidth=distance===orbit?1.16/r:.84/r
    c.beginPath()
    c.arc(0,0,distance,0,TAU)
    c.stroke()
  }
  glint(-orbit,0,6*unit/r,'#fff5cf')
  glint(orbit,0,6*unit/r,'#fff5cf')
  c.scale(radius,radius)
  oval(0,0,1.02,1.02,'#fffcd2')
  oval(0,0,1,1,wash(-1,1,[0,'#fffdec'],[.62,'#fff4c1'],[1,'#ffd995']))
  // Pale lunar maria and craters.
  for(const [cx,cy,size] of [[-.66,.25,.19],[-.47,.42,.16],[-.59,.57,.09],[-.23,.55,.07],[.51,-.58,.16],[.69,-.43,.09],[.28,-.55,.055],[.6,.36,.084],[-.6,-.32,.06]]) {
    oval(cx,cy,size,size,'#ffc98c48')
    oval(cx-.015,cy-.024,size*.96,size*.84,'#ffe0a73d')
  }
  c.restore()
}

const styles = `
  :host { display:block; height:100%; isolation:isolate; }
  * { box-sizing:border-box; }
  [hidden] { display:none !important; }
  .frame {
    height:100%; overflow:auto; color-scheme:dark; background:#0a0e24;
    padding: env(safe-area-inset-top) env(safe-area-inset-right)
             env(safe-area-inset-bottom) env(safe-area-inset-left);
    font:400 16px/1.35 "Segoe UI", Roboto, system-ui, sans-serif;
    color:#fff6de; text-align:center; -webkit-text-size-adjust:100%;
  }
  .frame:focus { outline:none; }
  main { position:relative; height:100%; overflow:hidden; }
  canvas { position:absolute; inset:0; width:100%; height:100%; pointer-events:none; }
  button {
    color:#fff9eb; border:1px solid #d9dcff45; border-radius:99px;
    background:#28315588; font:600 var(--small)/1.28 "Segoe UI", Roboto, system-ui,sans-serif;
    min-height:44px; padding:10px 19px; cursor:pointer; touch-action:manipulation;
    display:inline-flex; gap:9px; justify-content:center; align-items:center;
    -webkit-tap-highlight-color:transparent;
  }
  button:focus-visible { outline:3px solid #ffda90; outline-offset:3px; }
  button:active { background:#505980; }
  @media(hover:hover) { button:hover { background:#404c78; } }
  svg { height:19px; width:19px; fill:none; stroke:currentColor; stroke-width:1.65;
    stroke-linejoin:round; stroke-linecap:round; flex:none; }
  .quiet,.close { position:absolute; top:var(--inset); }
  .quiet { left:var(--inset); color:#eef0ff; background:none; border-color:transparent;
    font-size:13px; font-weight:500; padding:8px; gap:6px; }
  .close { right:var(--inset); width:44px; padding:0; }
  .close svg { width:22px; height:22px; }
  .copy { position:absolute; left:0; width:100%; padding:0 10px; }
  .cue { top:var(--top); }
  .label { display:flex; align-items:center; justify-content:center; gap:10px;
    text-transform:uppercase; font-weight:600; font-size:var(--label);
    letter-spacing:.17em; color:#ffdda6; }
  .label:before,.label:after { content:""; width:4px; height:4px;
    transform:rotate(45deg); background:#ffd495; }
  time { letter-spacing:.05em; font-variant-numeric:tabular-nums; }
  time:before { content:"·"; padding-right:9px; }
  h1 { font:normal var(--title)/1.08 Georgia, "Times New Roman", serif;
    margin:var(--gap) 0; letter-spacing:-.025em; text-wrap:balance; }
  p { margin:0; text-wrap:balance; }
  .guide { font-size:var(--body); color:#e1e6ff; }
  .support { bottom:var(--base); }
  .note { margin:0 auto var(--space); color:#eaecff; font-size:var(--body); line-height:1.48; }
  .note strong { font-weight:500; color:#fff1cd; }
  .actions { display:flex; gap:10px; justify-content:center; }
  .mode svg { color:#96dfd1; }
  .done { color:#1b173a; background:#ffe1aa; }
  .done:hover,.done:active { background:#fff0c7; }
  .wide .copy { width:46%; padding:0 4px; }
  .wide .actions button { padding-inline:12px; }
  .wide .mode { padding-inline:16px; }
  .wide .again { gap:5px; }

  .wide .label { gap:7px; }
  .wide .guide { margin:auto; }
  .wide .quiet { padding-left:0; }
  .sound { position:absolute; right:calc(var(--inset) + 52px); top:var(--inset); padding:8px 14px; background:#111b3bc9; }
  .sound svg,.paths svg { color:#9ce4d5; }
  .sound.on { border-color:#9ce4d5; color:#bcf5e6; }
  .sound.blocked { border-color:#ffdda6; color:#ffdda6; }
  .paths { width:44px; padding:0; }
  .options { margin:auto; width:min(370px,94%); max-height:94%; overflow:auto; padding:20px;
    background:linear-gradient(150deg,#252f55,#101932); color:#fff7e3; border:1px solid #838fad66;
    border-radius:24px; box-shadow:0 15px 70px #05091aab; text-align:left; }
  .options::backdrop { background:#070b21a6; }
  .options header { display:flex; align-items:center; justify-content:space-between; gap:8px; }
  .options h2 { font:normal 26px Georgia,serif; margin:0; }
  .options p { color:#d8dff8; margin:6px 0 16px; font-size:14px; }
  .options .back { padding:0; width:44px; }
  .options .list { display:grid; gap:8px; }
  .list button { justify-content:start; border-radius:15px; padding:10px 14px; text-align:left; }
  .list button[aria-pressed=true] { border-color:#99ddcf; background:#254354; }
  .list small { font-weight:400; font-size:13px; color:#d5e0f6; display:block; margin-top:3px; }
  .options label { display:flex; gap:12px; align-items:center; margin-top:14px; font-size:14px; }
  .options input { min-width:0; flex:1; height:40px; accent-color:#9ee3d3; }
  .options output { min-width:38px; }
  .options .feedback { margin:4px 0; }
  .wide .note,.wide .guide { max-width:420px; }
  .paths span { display:none; }
  @media(min-width:940px) {
    .wide .paths { width:auto; padding-inline:16px; }
    .wide .paths span { display:inline; }
  }
  .wide .actions { gap:6px; }
  @media(max-width:380px) { .sound { width:44px; padding:0; } .sound span { display:none; } .blocked svg { display:none; } .blocked span { display:inline; } }
  @media(max-width:620px) { .wide .actions button { padding-inline:8px; } .wide .mode svg { display:none; } }
  @media(min-width:940px) and (min-height:570px) {
    .wide .cue { top:22%; } .wide .support { bottom:18%; }
    .wide .actions button:not(.paths) { padding-inline:22px; }
  }
  @media(max-height:475px) { .options { padding:12px 16px; } .options p { margin:2px 0 8px; } }

`

// Private, untimed prompts. Each step is skippable, including any sense
// that is hard to use. The shared clock keeps running independently.
const exercises = [
  ['Five senses','Explore what’s around you',[
    ['Find a color','Look for five things you can see.','Try a patch of light or a familiar shape.'],
    ['Feel a texture','Notice four things you can feel.','Your sleeves, your seat, the air, the floor.'],
    ['Listen softly','Listen for three sounds.','Try one nearby and one farther away.'],
    ['Notice a scent','Find two smells, if you can.','A familiar scent from memory works too.'],
    ['One taste','Notice one taste.','A sip of water is enough.']
  ]],
  ['Ease tension','Let your body settle',[
    ['Find support','Notice where you feel supported.','Let the chair or floor take your weight.'],
    ['Soften a little','Let your jaw rest if that feels good.','Your shoulders can drop a little, too.'],
    ['Uncurl','Let your hands rest comfortably.','Breathe however feels natural.']
  ]],
  ['Take space','Pause a difficult conversation',[
    ['Pause here','You can wait before replying.','What you feel matters.'],
    ['Name it','“I’m noticing…”','A feeling, an urge, or just a sensation.'],
    ['Make room','You can care and still need space.','“I need a little time to settle.”'],
    ['Reconnect','When you both feel ready…','“Can we pick a time to talk again?”']
  ]],
  ['Study reset','Find a manageable next step',[
    ['Settle in','Let your eyes rest on something still.','One result can’t define your future.'],
    ['Make it small','What’s one thing within reach?','A page, a single question, or a break.'],
    ['Start gently','Try the first line when you’re ready.','It’s okay to mark a tricky part for later.']
  ]]
]

// Two breaths, then one prompt from each path. Derive both cues and sounds
// from the invitation clock so a delayed frame never queues missed prompts.
const tour=[[0,0],[1,1],[2,2],[3,1]]

// Decode the bundled CC0 recordings
// in memory so looping also works in WebViews without HTTP range requests.
function soundPlayer(report){
  let ctx, gain, source, blocked, generation=0, level=.28
  function stop(){
    clearTimeout(blocked)
    generation++
    if(!source)return
    const now=ctx.currentTime
    gain.gain.cancelScheduledValues(now)
    gain.gain.setTargetAtTime(0,now,.095)
    source.stop(now+.52)
    source=null
  }
  async function play(name){
    stop()
    if(!name){report('');return}
    const id=generation
    report(null,'Loading…')
    try{
      ctx ||= new AudioContext()
      // Some WebViews leave resume pending until a local gesture.
      blocked=setTimeout(()=>{
        if(id===generation && ctx.state==='suspended')report(null,'Tap to play')
      },800)
      await ctx.resume()
      if(id!==generation)return
      clearTimeout(blocked)
      const response=await fetch(name+'.ogg')
      if(id!==generation)return
      if(!response.ok)throw Error()
      const buffer=await ctx.decodeAudioData(await response.arrayBuffer())
      if(id!==generation)return
      source=ctx.createBufferSource()
      source.buffer=buffer
      source.loop=true
      gain=ctx.createGain()
      gain.gain.value=0
      gain.gain.setTargetAtTime(level,ctx.currentTime,.45)
      source.connect(gain).connect(ctx.destination)
      source.start()
      report(name)
    }catch(error){
      if(id!==generation)return
      stop()
      if(error.name==='NotAllowedError')report(null,'Tap to play')
      else report('','Sound unavailable. Try again or stay in quiet.')
    }
  }
  return {play,resume(){
    if(ctx?.state==='suspended')ctx.resume().catch(()=>{})
  },volume(value){
    level=value
    if(source)gain.gain.setTargetAtTime(level,ctx.currentTime,.045)
  },dispose(){
    stop()
    if(ctx)setTimeout(()=>ctx.close().catch(()=>{}),550)
  }}
}
const reminders = [
  '<strong>What you feel matters.</strong><br>There’s more ahead than this moment.',
  'Maybe get some water, or say,<br>“Can we come back to this later?”'
]
const icon = d => '<svg aria-hidden="true" viewBox="0 0 24 24"><path d="'+d+'"/></svg>'
const leaf = icon('M4 21C7 13 13 13 17 8 M6 17C-1 3 16 7 21 3C21 21 12 20 6 17Z')
const sounds=[['waves','River'],['rain','Rain'],['forest','Forest'],['','Silence']]
const xIcon=icon('M6 6L18 18 M18 6L6 18')

export function mountBreathe(root,{start=Date.now(),remote,close,quiet,shared}) {
  const shadow = root.shadowRoot || root.attachShadow({mode:'open'})
  shadow.innerHTML = `<style>${styles}</style>
    <div class="frame" tabindex="-1">
      <main aria-label="A quiet minute by the lake">
        <canvas class="lake" role="img" aria-label="Two cats sit side by side on a dock, watching moonlight ripple across a mountain lake."></canvas>
        <canvas class="glow" aria-hidden="true"></canvas>
        <button class="quiet" aria-label="Mute invites for 1h on this device and close">
          ${icon('M2 2L22 22 M18 14V9a6 6 0 0 0-9-5 M6 6Q5 7 5 10Q5 15 3 17H17 M10 20Q12 23 14 20')}
          Mute invites for 1h
        </button>
        <button class="sound" aria-label="Nature sounds" aria-haspopup="dialog">
          ${icon('M3 11V13 M7 7V17 M12 3V21 M17 6V18 M21 10V14')}<span>Sounds</span>
        </button>
        <button class="close" aria-label="Close">${xIcon}</button>
        <div class="copy cue">
          <div class="label"><span></span><time role="timer"></time></div>
          <div role="status" aria-atomic="true"><h1></h1><p class="guide"></p></div>
        </div>
        <div class="copy support">
          <p class="note"></p>
          <div class="actions">
            <button class="previous" aria-label="Previous step">${icon('M15 6L9 12L15 18')}</button>
            <button class="mode"></button>
            <button class="again">${icon('M3 4V10H9 M3 10A9 9 0 1 1 5 18')} Replay solo</button>
            <button class="done">Done</button>
            <button class="paths" title="More exercises" aria-label="More exercises" aria-haspopup="dialog">${icon('M12 2L15 9L22 12L15 15L12 22L9 15L2 12L9 9Z M3 2V6 M1 4H5')}<span>More exercises</span></button>
          </div>
        </div>
        <dialog class="options" aria-labelledby="choices">
          <header><h2 id="choices"></h2><button class="back" aria-label="Back to lake">${xIcon}</button></header>
          <section class="audio">
            <p>Sounds change every 20 seconds. Pick one to keep it on this device, or choose Silence.</p>
            <div class="list">${sounds.map(([key,name])=>`<button data-track="${key}" aria-pressed="${!key}">${name}</button>`).join('')}</div>
            <label>Volume<input type="range" min="0" max="100" value="28"/><output>28%</output></label>
            <p class="feedback" role="status"></p>
          </section>
          <section class="exercises">
            <p>Go at your pace. Skip any step. Your choices stay on this device.</p>
            <div class="list">${exercises.map(([title,detail],i)=>`<button data-path="${i}"><span>${title}<small>${detail}</small></span></button>`).join('')}
              <button data-path="-1">Return to the timed pause</button>
            </div>
          </section>
        </dialog>
      </main>
    </div>`
  const get = selector => shadow.querySelector(selector)
  const main=get('main'), mode=get('.mode'), timer=get('time'), again=get('.again')
  const motion=window.matchMedia('(prefers-reduced-motion: reduce)')
  let layout, details, light, frame, lastDraw=-Infinity, lastTime, previousCue
  let path=-1, step=0, replay=false, disposed=false, lastReminder
  const options=get('.options'), previous=get('.previous'), sound=get('.sound')
  let manualTrack, currentTrack, autoPath, needsTap=false
  const player=soundPlayer((track,message='')=>{
    if(disposed)return
    get('.feedback').textContent=message
    needsTap=message==='Tap to play'
    sound.classList.toggle('blocked',needsTap)
    sound.setAttribute('aria-label',needsTap?'Tap to play nature sounds':'Nature sounds')
    if(needsTap)get('.sound span').textContent='Play'
    if(track===null)return
    sound.classList.toggle('on',!!track)
    get('.sound span').textContent=track?sounds.find(([key])=>key===track)[1]:'Sounds'
    for(const button of shadow.querySelectorAll('[data-track]'))
      button.setAttribute('aria-pressed',String(button.dataset.track===track))
  })
  get('input').oninput=e=>{
    player.volume(e.target.valueAsNumber/100)
    get('output').value=e.target.value+'%'
  }
  for(const button of shadow.querySelectorAll('[data-track]'))
    button.onclick=()=>{
      manualTrack=currentTrack=button.dataset.track
      player.play(currentTrack)
    }
  function resume(){if(currentTrack)player.resume()}
  window.addEventListener('breathe-audio-ready',resume)
  function menu(audio){
    get('h2').textContent=audio?'Nature sounds':'Choose a pause'
    get('.audio').hidden=!audio
    get('.exercises').hidden=audio
    options.showModal()
    options.scrollTop=0
  }
  sound.onclick=()=>{
    if(needsTap)player.play(currentTrack)
    else resume()
    menu(true)
  }
  get('.paths').onclick=()=>menu(false)
  get('.back').onclick=()=>options.close()
  function choose(index,initial=0){
    path=index;step=initial;lastReminder=undefined
    options.close()
    refresh()
    const target=mode.hidden?again:mode
    target.focus()
  }
  for(const button of shadow.querySelectorAll('[data-path]'))
    button.onclick=()=>choose(Number(button.dataset.path))
  let touched=false
  main.addEventListener('pointerdown',()=>{touched=true})
  main.addEventListener('keydown',()=>{touched=true})
  get('.quiet').hidden=!remote
  get('.quiet').addEventListener('click',()=>{
    try { quiet() } finally { close() }
  })
  get('.close').addEventListener('click',close)
  get('.done').addEventListener('click',close)
  function key(event) {
    if(event.key==='Escape' && !event.defaultPrevented) { event.preventDefault(); if(options.open)options.close();else close() }
  }
  window.addEventListener('keydown',key)
  function resize(){
    const w=main.clientWidth
    const available=main.parentElement.clientHeight
    if (!w || !available || disposed) return
    const wide=w>=490 && (w>available*1.23 || available<470)
    main.style.minHeight=wide?'320px':'510px'
    const h=main.clientHeight
    const dpr=Math.min(2.5,window.devicePixelRatio||1,Math.sqrt(3000000/(w*h)))
    if(layout && layout.w===w && layout.h===h && layout.wide===wide && layout.dpr===dpr) return
    const unit=wide ? Math.min(h/440,w/670) : Math.min(h/755,w/367)
    const x=wide ? w*.728 : w/2
    const horizon=h*(wide ? .51 : .523)
    const moon=h*(wide ? .265 : h<610 ? .375 : .352)
    const r=Math.min(w*.16,h*(wide ? .119 : .076))
    const foot=h*(wide ? .89 : h<610 ? .705 : .737)
    layout={w,h,x,moon,horizon,wide,r,foot,unit,dpr}
    main.classList.toggle('wide',wide)
    const base=wide?Math.max(13,h*.107):clamp(h*.041,14,60)
    const vars={
      inset:clamp(h*.019,6,24),top:wide?Math.max(56,h*.183):Math.max(57,h*.089),base,
      gap:clamp(h*.011,5,15),space:clamp(h*.024,12,32),
      title:Math.min(w*(wide ? .058 : .116),clamp(h*(wide ? .093 : .062),29,58)),
      label:clamp(h*.014,10,13),body:Math.min(w*(wide ? .025 : .045),clamp(h*.020,14,19)),small:clamp(h*.018,14,17)
    }
    for (const [name,value] of Object.entries(vars)) main.style.setProperty('--'+name,value+'px')
    for(const canvas of shadow.querySelectorAll('canvas')){
      canvas.width=Math.round(w*dpr)
      canvas.height=Math.round(h*dpr)
      const context=canvas.getContext('2d')
      context.scale(dpr,dpr)
      if(canvas.className==='lake') details=paintLake(context,layout)
      else light=context
    }
    refresh()
  }
  function tick(now){
    if(disposed || !layout) return
    // Use the shared clock even after backgrounding or joining mid-cycle.
    const elapsed=clamp((Date.now()-start)/1000,0,60)
    const done=elapsed>=60
    // Never leave an unattended invitation covering someone’s desktop.
    if(done&&remote&&!touched){close();return}
    const remaining=Math.ceil(60-elapsed)
    if(remaining!==lastTime){
      timer.textContent=remaining===60?'1:00':'0:'+String(remaining).padStart(2,'0')
      lastTime=remaining
    }
    const t=elapsed%10
    const track=done?'':manualTrack??sounds[Math.floor(elapsed/20)][0]
    if(currentTrack!==track){
      currentTrack=track
      player.play(track)
    }
    const manual=path>=0
    autoPath=!manual && !done && elapsed>=20 ? tour[Math.floor(elapsed/10)-2] : null
    const finished=done&&!manual
    const active=manual?path:autoPath?.[0]
    const steps=exercises[active]?.[2]
    const cue=steps?steps[manual?step:autoPath[1]]:done?['Take your time','You can stay here a little longer.']
      :[t<4?'Breathe in':'Breathe out','Gently, at your own pace.']
    const reminder=steps?cue[2]:reminders[done?1:0]
    if(lastReminder!==reminder){
      lastReminder=reminder
      const focusMode=shadow.activeElement===mode
      timer.hidden=manual||done
      mode.hidden=finished
      previous.hidden=!manual||step===0
      again.hidden=get('.done').hidden=!finished
      get('.label span').textContent=manual?exercises[path][0]+' · '+(step+1)+' / '+steps.length
        :autoPath?exercises[active][0]:done?'Minute complete':replay||!shared?'Quiet minute':remote?'Pause invitation':'Shared pause'
      mode.innerHTML=manual?(step+1===steps.length?'Back to lake':'Next step')
        :leaf+(autoPath?' Stay here':' Try grounding instead')
      if(steps)get('.note').textContent=reminder
      else get('.note').innerHTML=reminder
      if(finished&&focusMode)again.focus()
    }
    if(previousCue!==cue[0]){
      previousCue=cue[0]
      get('h1').textContent=cue[0]
      get('.guide').textContent=cue[1]
    }
    if(lastDraw===-Infinity || (!motion.matches && (now-lastDraw>=40 || done))){
      const phase=t<4?t/4:(10-t)/6
      const amount=motion.matches || steps ? .5 : (1-Math.cos(phase*Math.PI))/2
      paintLight(light,layout,details,amount,motion.matches?0:elapsed)
      lastDraw=now
    }
    if(!done) frame=requestAnimationFrame(tick)
  }
  function refresh(){
    cancelAnimationFrame(frame)
    lastDraw=-Infinity
    tick(performance.now())
  }
  previous.onclick=()=>{step--;refresh();if(!step)mode.focus()}
  mode.onclick=()=>{
    if(autoPath)choose(...autoPath)
    else if(path<0)choose(0)
    else if(step+1===exercises[path][2].length)choose(-1)
    else{step++;refresh()}
  }
  again.addEventListener('click',()=>{
    start=Date.now()
    replay=true
    refresh()
    mode.focus()
  })
  const observer=new ResizeObserver(resize)
  observer.observe(main.parentElement)
  motion.addEventListener('change',refresh)
  resize()
  get('.frame').focus({preventScroll:true})
  return ()=>{
    disposed=true
    player.dispose()
    options.close()
    cancelAnimationFrame(frame)
    observer.disconnect()
    motion.removeEventListener('change',refresh)
    window.removeEventListener('breathe-audio-ready',resume)
    window.removeEventListener('keydown',key)
    shadow.replaceChildren()
  }
}
