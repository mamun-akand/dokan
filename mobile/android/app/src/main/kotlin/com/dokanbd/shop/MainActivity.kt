package com.dokanbd.shop

import android.app.NotificationChannel
import android.app.NotificationManager
import android.content.ComponentName
import android.content.ContentResolver
import android.content.Intent
import android.media.AudioAttributes
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.os.PowerManager
import android.provider.Settings
import androidx.core.app.NotificationManagerCompat
import io.flutter.embedding.android.FlutterActivity
import io.flutter.embedding.engine.FlutterEngine
import io.flutter.plugin.common.MethodChannel

class MainActivity : FlutterActivity() {
    private var device: MethodChannel? = null

    // The order a ring was answered with, until Flutter is ready to open it.
    private var pendingOrder: Int? = null

    private val sounds = listOf(
        "alarm" to "Loud alarm",
        "chime" to "Bell chime",
        "doorbell" to "Doorbell",
        "register" to "Cash register",
        "voice_en" to "Voice (English)",
        "voice_bn" to "Voice (Bangla)",
    )

    // Where each maker hides "let this app start in the background". Tried in order; the first
    // one the phone has is opened. Phones without any of them simply skip the step.
    private val autostartScreens = listOf(
        "com.miui.securitycenter" to "com.miui.permcenter.autostart.AutoStartManagementActivity",
        "com.coloros.safecenter" to "com.coloros.safecenter.permission.startup.StartupAppListActivity",
        "com.coloros.safecenter" to "com.coloros.safecenter.startupapp.StartupAppListActivity",
        "com.oppo.safe" to "com.oppo.safe.permission.startup.StartupAppListActivity",
        "com.vivo.permissionmanager" to "com.vivo.permissionmanager.activity.BgStartUpManagerActivity",
        "com.iqoo.secure" to "com.iqoo.secure.ui.phoneoptimize.AddWhiteListActivity",
        "com.transsion.phonemanager" to "com.itel.autobootmanager.activity.AutoBootMgrActivity",
        "com.huawei.systemmanager" to "com.huawei.systemmanager.startupmgr.ui.StartupNormalAppListActivity",
        "com.huawei.systemmanager" to "com.huawei.systemmanager.optimize.process.ProtectActivity",
        "com.oneplus.security" to "com.oneplus.security.chainlaunch.view.ChainLaunchAppListActivity",
        "com.samsung.android.lool" to "com.samsung.android.sm.ui.battery.BatteryActivity",
        "com.asus.mobilemanager" to "com.asus.mobilemanager.autostart.AutoStartActivity",
        "com.letv.android.letvsafe" to "com.letv.android.letvsafe.AutobootManageActivity",
    )

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        answered(intent)
        OrderRing.ensureChannels(this)
    }

    override fun onNewIntent(intent: Intent) {
        super.onNewIntent(intent)
        answered(intent)
        pendingOrder?.let { id -> device?.invokeMethod("openOrder", id)?.also { pendingOrder = null } }
    }

    /** Opened from a ringing order: stop the ring, and hand the order to Flutter. */
    private fun answered(intent: Intent?) {
        val id = intent?.getIntExtra(OrderRing.EXTRA_ORDER, 0) ?: 0
        if (id <= 0) return
        intent?.removeExtra(OrderRing.EXTRA_ORDER)
        OrderRing.cancel(this, id)
        pendingOrder = id
    }

    override fun configureFlutterEngine(flutterEngine: FlutterEngine) {
        super.configureFlutterEngine(flutterEngine)

        // What the "make sure the phone rings" sheet asks: are notifications allowed, is the app
        // exempt from battery limits, and does this phone have an autostart page to open.
        val channel = MethodChannel(flutterEngine.dartExecutor.binaryMessenger, "dokan/device")
        device = channel
        channel.setMethodCallHandler { call, result ->
            when (call.method) {
                "takeAnsweredOrder" -> result.success(pendingOrder.also { pendingOrder = null })
                "stopRing" -> {
                    (call.arguments as? Int)?.let { OrderRing.cancel(this, it) } ?: OrderRing.cancelAll(this)
                    result.success(true)
                }
                // Android 14 lets the user switch off "full screen" alerts; without it the ring is a banner only.
                "fullScreenAllowed" -> result.success(
                    Build.VERSION.SDK_INT < 34 || getSystemService(NotificationManager::class.java).canUseFullScreenIntent()
                )
                "openFullScreenSettings" -> {
                    val intent = Intent("android.settings.MANAGE_APP_USE_FULL_SCREEN_INTENT")
                        .setData(Uri.parse("package:$packageName"))
                        .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
                    result.success(launch(intent) || launch(Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(Settings.EXTRA_APP_PACKAGE, packageName).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)))
                }
                "notificationsEnabled" -> result.success(NotificationManagerCompat.from(this).areNotificationsEnabled())
                "openNotificationSettings" -> {
                    val intent = Intent(Settings.ACTION_APP_NOTIFICATION_SETTINGS)
                        .putExtra(Settings.EXTRA_APP_PACKAGE, packageName)
                        .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
                    result.success(launch(intent))
                }
                "batteryUnrestricted" -> {
                    val power = getSystemService(PowerManager::class.java)
                    result.success(Build.VERSION.SDK_INT < Build.VERSION_CODES.M || power.isIgnoringBatteryOptimizations(packageName))
                }
                "requestBatteryUnrestricted" -> {
                    val intent = Intent(Settings.ACTION_REQUEST_IGNORE_BATTERY_OPTIMIZATIONS)
                        .setData(Uri.parse("package:$packageName"))
                        .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
                    result.success(launch(intent) || launch(Intent(Settings.ACTION_IGNORE_BATTERY_OPTIMIZATION_SETTINGS).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)))
                }
                "hasAutostartSettings" -> result.success(autostartScreens.any { (pkg, cls) -> resolves(pkg, cls) })
                "openAutostartSettings" -> {
                    val opened = autostartScreens.firstOrNull { (pkg, cls) -> resolves(pkg, cls) }?.let { (pkg, cls) ->
                        launch(Intent().setComponent(ComponentName(pkg, cls)).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK))
                    } ?: false
                    result.success(opened)
                }
                "manufacturer" -> result.success(Build.MANUFACTURER)
                else -> result.notImplemented()
            }
        }
    }

    private fun resolves(pkg: String, cls: String): Boolean =
        Intent().setComponent(ComponentName(pkg, cls)).resolveActivity(packageManager) != null

    private fun launch(intent: Intent): Boolean = try {
        startActivity(intent)
        true
    } catch (_: Exception) {
        false
    }
}
