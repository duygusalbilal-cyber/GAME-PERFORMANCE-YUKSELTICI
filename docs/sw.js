const nameKey='pulsedesk-v2';
self.addEventListener('install',e=>e.waitUntil(caches.open(nameKey).then(c=>c.addAll(['./','index.html','app.js','icon.png','manifest.webmanifest']))));
self.addEventListener('fetch',e=>{
 if(e.request.url.startsWith(self.registration.scope))e.respondWith(caches.open(nameKey).then(async c=>(await c.match(e.request))||fetch(e.request)));
});

