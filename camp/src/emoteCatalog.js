// Stable names travel over the wire. Older clients can still decode the caption.
export const emotes = [
  ['play', 'Play', 5, 'gem', 'bounce', 'Playtime?'],
  ['read', 'Read', 1, 'book', 'peek', 'Study buddies?'],
  ['nap', 'Nap', 3, 'moon', 'float', 'Tiny nap time'],
  ['chat', 'Chat', 6, 'quest', 'wiggle', 'Psst, got a minute?'],
  ['boop', 'Boop', 4, 'star', 'boop', 'Boop! Got your nose.'],
  ['hug', 'Bear hug', 4, 'heart', 'hug', 'A big hug for you'],
  ['zoom', 'Zoomies', 5, 'boot', 'zoom', 'Catch me if you can!'],
  ['crown', 'Royalty', 0, 'crown', 'bow', 'All hail the study champ!'],
  ['dance', 'Disco', 6, 'gem', 'dance', 'Dance break!'],
  ['peek', 'Peekaboo', 2, 'chest', 'peek', 'I see you!'],
  ['cheer', 'On fire', 4, 'flame', 'bounce', 'You are on fire!'],
  ['kiss', 'Mwah', 4, 'heart', 'kiss', 'A kiss for you!'],
  ['spin', 'Tornado', 5, 'lotus', 'spin', 'Wheeeee!'],
  ['water', 'Sip sip', 0, 'water', 'bow', 'Water break together?'],
  ['sun', 'Rise up', 6, 'sun', 'float', 'Good morning, sunshine!'],
  ['grow', 'High five', 4, 'sprout', 'boop', 'Paw five! We did it!']
].map(([id, label, pose, icon, motion, caption]) => ({id, label, pose, icon, motion, caption}))

export const emoteFor = id => emotes.find(e => e.id === id)
export const validCoat = coat => Number.isInteger(coat) && coat >= 0 && coat < 5
