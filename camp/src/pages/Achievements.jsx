import React, { useEffect, useState } from "react";
import Item from "../Items";
import BlockCard from "../components/BlockCard";
import { api } from "../lib/api";

export default function Achievements() {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api.get("/achievements")
      .then((r) => { setItems(r.data); setLoading(false); })
      .catch(() => { setItems([]); setLoading(false); });
  }, []);

  const unlocked = items.filter((a) => a.unlocked);
  const locked = items.filter((a) => !a.unlocked);

  return <section className="panel" data-testid="achievements-card">
   <header><Item name="star"/><h2>Trophy room</h2><strong>{unlocked.length} / {items.length}</strong></header>
   {loading?'Opening…':!items.length?'Could not read achievements.':<div className="trophies">{[...unlocked,...locked].map(a=>
   <article key={a.id} data-testid={'ach-'+a.id} className={a.unlocked?'won':''}>
   <Item size={58} name={['quest','lotus','book','focus','sprout','sun','boot','crown'][a.id]}/>
   <h3>{a.name}</h3><p>{a.desc}</p>
   <div className="track"><i style={{width:Math.min(100,a.progress.cur/a.progress.target*100)+'%'}}/></div>
   <small>{a.unlocked?'Unlocked':a.progress.cur+' / '+a.progress.target}</small></article>)}</div>}</section>
}
