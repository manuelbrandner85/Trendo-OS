// Macht die App ohne Internet nutzbar: alle Dateien liegen nach dem ersten Öffnen im Browser.
"use strict";
const SPEICHER = "SUMME", VORN = "VORNE", DATEIEN = DATEILISTE;
addEventListener("install", e => e.waitUntil((async () => { const c = await caches.open(SPEICHER); await c.addAll(DATEIEN.map(d => new Request(d, { cache: "reload" }))); await skipWaiting(); })()));
addEventListener("activate", e => e.waitUntil((async () => { for (const k of await caches.keys()) if (k.startsWith(VORN) && k !== SPEICHER) await caches.delete(k); await clients.claim(); })()));
addEventListener("fetch", e => { if (e.request.method === "GET" && new URL(e.request.url).origin === location.origin) e.respondWith((async () => await caches.match(e.request, { ignoreSearch: true, cacheName: SPEICHER }) ?? fetch(e.request))()); });
