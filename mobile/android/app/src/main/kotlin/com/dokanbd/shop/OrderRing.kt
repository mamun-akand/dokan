package com.dokanbd.shop

import android.app.AlarmManager
import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.content.BroadcastReceiver
import android.content.ContentResolver
import android.content.Context
import android.content.Intent
import android.media.AudioAttributes
import android.media.AudioManager
import android.net.Uri
import android.os.Build
import androidx.core.app.NotificationCompat
import androidx.core.app.NotificationManagerCompat
import com.google.firebase.messaging.RemoteMessage
import io.flutter.plugins.firebase.messaging.FlutterFirebaseMessagingService

/**
 * A new order, rung like an incoming call. The server sends it as data only (see
 * FirebasePushSender, "ring"), so nothing is shown by Firebase itself; this posts one notification
 * that
 *  - wakes a sleeping or locked phone with IncomingOrderActivity (the full-screen intent),
 *  - stays as a heads-up banner over whatever app is open,
 *  - repeats its sound on the alarm stream (FLAG_INSISTENT) until someone opens or stops it,
 *  - goes quiet after [RING_FOR_MS] or "Stop ringing", but stays in the shade so the order is not lost.
 */
object OrderRing {
    const val EXTRA_ORDER = "dokan.orderId"
    const val ACTION_STOP = "com.dokanbd.shop.STOP_RING"
    const val ACTION_TIMEOUT = "com.dokanbd.shop.RING_TIMEOUT"

    /** Like a call left unanswered: long enough to be heard across the shop, not all night. */
    const val RING_FOR_MS = 3 * 60 * 1000L

    private val sounds = setOf("alarm", "chime", "doorbell", "register", "voice_en", "voice_bn")

    data class Order(val id: Int, val title: String, val body: String, val sound: String, val bangla: Boolean)

    fun from(intent: Intent): Order? = from { intent.getStringExtra(it) }

    fun from(data: Map<String, String>): Order? = from { data[it] }

    private fun from(field: (String) -> String?): Order? {
        if (field("ring") != "1") return null
        val id = field("headerId")?.toIntOrNull() ?: return null
        val sound = field("sound")?.takeIf { it in sounds } ?: "alarm"
        return Order(
            id = id,
            title = field("title").orEmpty(),
            body = field("body").orEmpty(),
            sound = sound,
            bangla = field("lang") == "bn",
        )
    }

    private val channelLabels = listOf(
        "alarm" to "Loud alarm",
        "chime" to "Bell chime",
        "doorbell" to "Doorbell",
        "register" to "Cash register",
        "voice_en" to "Voice (English)",
        "voice_bn" to "Voice (Bangla)",
    )

    /**
     * The ring channels, on the alarm stream: loud on a crowded counter, played with the screen off,
     * and not tied to the notification volume that gets turned down by mistake. Made here as well as
     * at launch, so a push that lands before the app was ever opened after an update still rings.
     */
    fun ensureChannels(context: Context) {
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.O) return
        val manager = context.getSystemService(NotificationManager::class.java) ?: return

        // Earlier builds rang on the notification stream ("new_order_*"); those channels are gone so
        // their muted-by-accident settings do not carry over.
        for ((name, _) in channelLabels) manager.deleteNotificationChannel("new_order_$name")
        manager.deleteNotificationChannel("new_order_silent")

        val attributes = AudioAttributes.Builder()
            .setUsage(AudioAttributes.USAGE_ALARM)
            .setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION)
            .build()

        for ((name, label) in channelLabels) {
            if (manager.getNotificationChannel("order_$name") != null) continue
            manager.createNotificationChannel(
                NotificationChannel("order_$name", "New orders - $label", NotificationManager.IMPORTANCE_HIGH).apply {
                    description = "Rings when an order comes in"
                    setSound(soundUri(context, name), attributes)
                    enableVibration(true)
                    vibrationPattern = longArrayOf(0, 300, 150, 300, 150, 500, 200, 300, 150, 300)
                    setBypassDnd(true)
                    lockscreenVisibility = Notification.VISIBILITY_PUBLIC
                }
            )
        }
        if (manager.getNotificationChannel("order_silent") == null) {
            manager.createNotificationChannel(
                NotificationChannel("order_silent", "New orders - silent", NotificationManager.IMPORTANCE_DEFAULT).apply {
                    description = "New orders without a sound"
                    setSound(null, null)
                    enableVibration(true)
                }
            )
        }
    }

    fun ring(context: Context, order: Order) {
        // Heard twice (the messaging service and the broadcast both carry it): ring once, not restart.
        if (isRinging(context, order.id)) return
        ensureChannels(context)

        val full = Intent(context, IncomingOrderActivity::class.java)
            .putExtra(EXTRA_ORDER, order.id)
            .putExtra("title", order.title)
            .putExtra("body", order.body)
            .putExtra("bangla", order.bangla)
            .putExtra("sound", order.sound)
            .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_NO_USER_ACTION)

        val builder = base(context, order, "order_${order.sound}")
            .setCategory(NotificationCompat.CATEGORY_CALL)
            .setPriority(NotificationCompat.PRIORITY_MAX)
            .setOngoing(true)
            .setFullScreenIntent(activity(context, order.id, full), true)
            .addAction(0, if (order.bangla) "অর্ডার খুলুন" else "Open order", openApp(context, order.id))
            .addAction(0, if (order.bangla) "রিং বন্ধ" else "Stop ringing", broadcast(context, order, ACTION_STOP))

        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.O) {
            builder.setSound(soundUri(context, order.sound), AudioManager.STREAM_ALARM)
                .setVibrate(longArrayOf(0, 300, 150, 300, 150, 500, 200, 300, 150, 300))
        }

        val notification = builder.build().apply { flags = flags or Notification.FLAG_INSISTENT }
        notify(context, order.id, notification)

        // Unanswered: go quiet after a while, as a call does. An alarm, because this receiver is long gone by then.
        val alarms = context.getSystemService(AlarmManager::class.java)
        val at = System.currentTimeMillis() + RING_FOR_MS
        val timeout = broadcast(context, order, ACTION_TIMEOUT)
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.M) alarms?.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, at, timeout)
        else alarms?.set(AlarmManager.RTC_WAKEUP, at, timeout)
    }

    /** Stops the ringing but keeps the order in the shade, quietly, until someone opens it. */
    fun quieten(context: Context, order: Order) {
        cancel(context, order.id)
        val notification = base(context, order, "order_silent")
            .setCategory(NotificationCompat.CATEGORY_MESSAGE)
            .setOnlyAlertOnce(true)
            .setSilent(true)
            .build()
        notify(context, order.id, notification)
    }

    fun cancel(context: Context, id: Int) = NotificationManagerCompat.from(context).cancel(TAG, id)

    /** Still ringing (not yet opened, stopped or quietened)? */
    fun isRinging(context: Context, id: Int): Boolean {
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.M) return false
        val manager = context.getSystemService(NotificationManager::class.java) ?: return false
        return manager.activeNotifications.any {
            it.tag == TAG && it.id == id && (Build.VERSION.SDK_INT < Build.VERSION_CODES.O || it.notification.channelId != "order_silent")
        }
    }

    fun cancelAll(context: Context) {
        val manager = context.getSystemService(NotificationManager::class.java) ?: return
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.M) {
            for (shown in manager.activeNotifications) if (shown.tag == TAG) manager.cancel(TAG, shown.id)
        }
    }

    /** What MainActivity reads to open the order once the app is in front. */
    fun openApp(context: Context, id: Int): PendingIntent = activity(
        context, id,
        Intent(context, MainActivity::class.java)
            .putExtra(EXTRA_ORDER, id)
            .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_SINGLE_TOP),
        offset = 1,
    )

    private const val TAG = "dokan-order"

    private fun base(context: Context, order: Order, channel: String) = NotificationCompat.Builder(context, channel)
        .setSmallIcon(R.mipmap.ic_launcher_monochrome)
        .setColor(0xFF14382C.toInt())
        .setContentTitle(order.title)
        .setContentText(order.body)
        .setStyle(NotificationCompat.BigTextStyle().bigText(order.body))
        .setVisibility(NotificationCompat.VISIBILITY_PUBLIC)
        .setContentIntent(openApp(context, order.id))
        .setAutoCancel(true)
        .setWhen(System.currentTimeMillis())
        .setShowWhen(true)

    private fun notify(context: Context, id: Int, notification: Notification) {
        try {
            NotificationManagerCompat.from(context).notify(TAG, id, notification)
        } catch (_: SecurityException) {
            // Notifications not allowed - the ring-setup sheet asks for them.
        }
    }

    private fun soundUri(context: Context, name: String): Uri =
        Uri.parse("${ContentResolver.SCHEME_ANDROID_RESOURCE}://${context.packageName}/raw/$name")

    private fun activity(context: Context, id: Int, intent: Intent, offset: Int = 0): PendingIntent =
        PendingIntent.getActivity(context, id * 4 + offset, intent, PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE)

    fun extras(intent: Intent): Order? {
        val id = intent.getIntExtra(EXTRA_ORDER, 0).takeIf { it > 0 } ?: return null
        return Order(id, intent.getStringExtra("title").orEmpty(), intent.getStringExtra("body").orEmpty(), intent.getStringExtra("sound") ?: "alarm", intent.getBooleanExtra("bangla", false))
    }

    private fun broadcast(context: Context, order: Order, action: String): PendingIntent = PendingIntent.getBroadcast(
        context, order.id * 4 + if (action == ACTION_STOP) 2 else 3,
        Intent(context, RingControlReceiver::class.java).setAction(action)
            .putExtra(EXTRA_ORDER, order.id).putExtra("title", order.title).putExtra("body", order.body)
            .putExtra("sound", order.sound).putExtra("bangla", order.bangla),
        PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE,
    )
}

/**
 * Where Firebase hands every message, app open, in the background or closed: a high-priority push
 * starts this service even on a sleeping phone. A ring is raised here natively, before Flutter is
 * even up, then the message goes on to the Flutter plugin as before (list refresh, in-app banner).
 */
class OrderMessagingService : FlutterFirebaseMessagingService() {
    override fun onMessageReceived(remoteMessage: RemoteMessage) {
        OrderRing.from(remoteMessage.data)?.let { OrderRing.ring(applicationContext, it) }
        super.onMessageReceived(remoteMessage)
    }
}

/** Firebase's raw broadcast - a second way in, on phones whose Play services still send it to every receiver. */
class OrderRingReceiver : BroadcastReceiver() {
    override fun onReceive(context: Context, intent: Intent) {
        val order = OrderRing.from(intent) ?: return
        OrderRing.ring(context, order)
    }
}

/** "Stop ringing" on the banner, and the alarm that ends an unanswered ring: quiet, but still there. */
class RingControlReceiver : BroadcastReceiver() {
    override fun onReceive(context: Context, intent: Intent) {
        val order = OrderRing.extras(intent) ?: return
        if (OrderRing.isRinging(context, order.id)) OrderRing.quieten(context, order)
    }
}
