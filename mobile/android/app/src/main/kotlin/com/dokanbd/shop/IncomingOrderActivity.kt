package com.dokanbd.shop

import android.animation.AnimatorSet
import android.animation.ObjectAnimator
import android.animation.ValueAnimator
import android.app.Activity
import android.app.KeyguardManager
import android.content.Intent
import android.graphics.Color
import android.graphics.Typeface
import android.graphics.drawable.GradientDrawable
import android.os.Build
import android.os.Bundle
import android.util.TypedValue
import android.view.Gravity
import android.view.View
import android.view.WindowManager
import android.widget.FrameLayout
import android.widget.ImageView
import android.widget.LinearLayout
import android.widget.TextView

/**
 * What a sleeping or locked phone lights up with when an order comes in: the shop's trolley pulsing on
 * the app's green, the order, and two answers - open it, or stop the ringing. Shown over the lock
 * screen; opening the order asks for the unlock first, as a call's "open app" does.
 *
 * Plain Android views, not Flutter: it has to appear at once, even with the app closed.
 */
class IncomingOrderActivity : Activity() {
    private var order: OrderRing.Order? = null
    private var pulse: AnimatorSet? = null

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        showOverLockScreen()
        bind(intent)
    }

    override fun onNewIntent(intent: Intent) {
        super.onNewIntent(intent)
        setIntent(intent)
        bind(intent)
    }

    override fun onDestroy() {
        pulse?.cancel()
        super.onDestroy()
    }

    private fun bind(intent: Intent) {
        val order = OrderRing.extras(intent) ?: return finish()
        this.order = order
        pulse?.cancel()
        setContentView(layout(order))
    }

    private fun open() {
        val order = order ?: return finish()
        OrderRing.cancel(this, order.id)
        val launch = Intent(this, MainActivity::class.java)
            .putExtra(OrderRing.EXTRA_ORDER, order.id)
            .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_SINGLE_TOP)

        val keyguard = getSystemService(KeyguardManager::class.java)
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O && keyguard?.isKeyguardLocked == true) {
            keyguard.requestDismissKeyguard(this, object : KeyguardManager.KeyguardDismissCallback() {
                override fun onDismissSucceeded() {
                    startActivity(launch)
                    finish()
                }
            })
        } else {
            startActivity(launch)
            finish()
        }
    }

    private fun stop() {
        order?.let { OrderRing.quieten(this, it) }
        finish()
    }

    @Suppress("DEPRECATION")
    private fun showOverLockScreen() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O_MR1) {
            setShowWhenLocked(true)
            setTurnScreenOn(true)
        } else {
            window.addFlags(WindowManager.LayoutParams.FLAG_SHOW_WHEN_LOCKED or WindowManager.LayoutParams.FLAG_TURN_SCREEN_ON)
        }
        window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
        window.statusBarColor = FOREST_LIGHT
        window.navigationBarColor = FOREST
    }

    private fun layout(order: OrderRing.Order): View {
        val root = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            gravity = Gravity.CENTER_HORIZONTAL
            background = GradientDrawable(GradientDrawable.Orientation.TL_BR, intArrayOf(FOREST_LIGHT, FOREST))
            setPadding(dp(28), dp(72), dp(28), dp(40))
        }

        root.addView(text(if (order.bangla) "নতুন অর্ডার এসেছে" else "New order", 15f, 0xCCFFFFFF.toInt(), bold = false))

        // The trolley, with a ring breathing out behind it: something is calling.
        val mark = FrameLayout(this)
        val halo = View(this).apply {
            background = GradientDrawable().apply { shape = GradientDrawable.OVAL; setColor(0x33B5E26B) }
        }
        mark.addView(halo, FrameLayout.LayoutParams(dp(150), dp(150), Gravity.CENTER))
        val logo = ImageView(this).apply {
            setImageResource(R.mipmap.ic_launcher)
            scaleType = ImageView.ScaleType.FIT_CENTER
        }
        mark.addView(logo, FrameLayout.LayoutParams(dp(112), dp(112), Gravity.CENTER))
        root.addView(mark, LinearLayout.LayoutParams(dp(190), dp(190)).apply { topMargin = dp(28) })

        pulse = AnimatorSet().apply {
            val grow = { prop: String -> ObjectAnimator.ofFloat(halo, prop, 0.75f, 1.25f).apply { repeatCount = ValueAnimator.INFINITE; duration = 1100 } }
            val fade = ObjectAnimator.ofFloat(halo, "alpha", 1f, 0f).apply { repeatCount = ValueAnimator.INFINITE; duration = 1100 }
            playTogether(grow("scaleX"), grow("scaleY"), fade)
            start()
        }

        root.addView(text(order.title, 30f, Color.WHITE, bold = true), wide(top = 28))
        root.addView(text(order.body, 18f, 0xE6FFFFFF.toInt(), bold = false), wide(top = 10))

        root.addView(View(this), LinearLayout.LayoutParams(0, 0, 1f))

        root.addView(button(if (order.bangla) "অর্ডার খুলুন" else "Open order", filled = true) { open() }, wide(top = 0, height = 64))
        root.addView(button(if (order.bangla) "রিং বন্ধ করুন" else "Stop ringing", filled = false) { stop() }, wide(top = 14, height = 56))
        return root
    }

    private fun text(value: String, size: Float, color: Int, bold: Boolean) = TextView(this).apply {
        text = value
        setTextColor(color)
        setTextSize(TypedValue.COMPLEX_UNIT_SP, size)
        gravity = Gravity.CENTER
        if (bold) typeface = Typeface.DEFAULT_BOLD
    }

    private fun button(label: String, filled: Boolean, onTap: () -> Unit) = TextView(this).apply {
        text = label
        gravity = Gravity.CENTER
        setTextSize(TypedValue.COMPLEX_UNIT_SP, 18f)
        typeface = Typeface.DEFAULT_BOLD
        setTextColor(if (filled) FOREST else Color.WHITE)
        background = GradientDrawable().apply {
            cornerRadius = dp(20).toFloat()
            if (filled) setColor(LIME) else setStroke(dp(2), 0x80FFFFFF.toInt())
        }
        isClickable = true
        setOnClickListener { onTap() }
    }

    private fun wide(top: Int, height: Int = LinearLayout.LayoutParams.WRAP_CONTENT) =
        LinearLayout.LayoutParams(LinearLayout.LayoutParams.MATCH_PARENT, if (height > 0) dp(height) else height).apply { topMargin = dp(top) }

    private fun dp(value: Int) = (value * resources.displayMetrics.density).toInt()

    private companion object {
        // AppColors in lib/core/theme.dart.
        const val FOREST = 0xFF14382C.toInt()
        const val FOREST_LIGHT = 0xFF2A6B4F.toInt()
        const val LIME = 0xFFB5E26B.toInt()
    }
}
