importScripts('https://www.gstatic.com/firebasejs/12.18.0/firebase-app-compat.js');
importScripts('https://www.gstatic.com/firebasejs/12.18.0/firebase-messaging-compat.js');
importScripts('firebase-config.js');

firebase.initializeApp(self.firebaseConfig);
const messaging = firebase.messaging();

// A tab that is open but not in front never sees the message itself; hand it the data so the
// page can ring the new-order chime and refresh its lists.
messaging.onBackgroundMessage(async (payload) => {
  const clients = await self.clients.matchAll({ type: 'window', includeUncontrolled: true });
  for (const client of clients) client.postMessage({ type: 'push', data: payload.data || {}, title: payload.notification?.title, body: payload.notification?.body });
});
