import React from 'react'

export default function Text({value}){
 return String(value).split(/\/\/|\n/).map((part,i)=>part.startsWith('@')?
  <span key={i} className="bMath">{part.slice(1).split(/(\[[^\]]+\])/g).map((item,k)=>item.startsWith('[')?<span key={k} className="bMatrix">{item.slice(1,-1).split(';').map((row,j)=><span key={j}>{row}</span>)}</span>:item)}</span>
 :<span className="bLine" key={i}>{part}</span>)
}
