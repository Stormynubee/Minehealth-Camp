import React from "react";
import Item from "../Items"

export default function BlockCard({ title, icon, accent = "var(--grass)", children, className = "", action, testId }) {
  return (
    <section className={`block-card-static panel ${className}`} data-testid={testId}>
      {(title || action) && (
        <header><Item name={/JEE|Study|Chapter/i.test(title)?'book':/Time|Focus|Timer/i.test(title)?'focus':/Ideas|Creative/i.test(title)?'sun':/Career|Opport/i.test(title)?'boot':'gem'} size={30}/><h2>{title}</h2>
          {action}
        </header>
      )}
      {children}
    </section>
  );
}
