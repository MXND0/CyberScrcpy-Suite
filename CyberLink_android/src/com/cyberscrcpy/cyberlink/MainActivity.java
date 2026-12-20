package com.cyberscrcpy.cyberlink;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.graphics.Color;
import android.graphics.Insets;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.net.wifi.WifiManager;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.provider.Settings;
import android.text.InputType;
import android.text.TextUtils;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.view.Window;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.widget.FrameLayout;
import android.widget.ArrayAdapter;
import android.widget.Button;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.Spinner;
import android.widget.TextView;
import org.json.JSONArray;
import org.json.JSONObject;
import java.util.ArrayList;
import java.util.List;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

public class MainActivity extends Activity {

    private static final int C_BG_MAIN = Color.parseColor("#080B12");
    private static final int C_BG_CARD = Color.parseColor("#121829");
    private static final int C_BG_INPUT = Color.parseColor("#090D16");
    private static final int C_BORDER = Color.parseColor("#273452");
    private static final int C_YELLOW = Color.parseColor("#FCEE09");
    private static final int C_CYAN = Color.parseColor("#00F0FF");
    private static final int C_GREEN = Color.parseColor("#00FF9C");
    private static final int C_ALERT = Color.parseColor("#FF2A6D");
    private static final int C_TEXT = Color.parseColor("#EAF2FF");
    private static final int C_MUTED = Color.parseColor("#8C9BB8");

    private SharedPreferences prefs;
    private final ExecutorService executor = Executors.newSingleThreadExecutor();
    private final Handler ui = new Handler(Looper.getMainLooper());

    private EditText etIp, etPort, etPin;
    private TextView tvHostStatus, tvUsbChip, tvWifiChip, tvStreamChip, tvLog;
    private Button btnModeUsb, btnModeWifi;
    private Spinner spProfiles;
    private final List<String> profileList = new ArrayList<String>();
    private ArrayAdapter<String> profileAdapter;

    private String selectedLink = "wifi";
    private boolean isEn = false;

    private String t(String es, String en) {
        return isEn ? en : es;
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        prefs = getSharedPreferences("cyberlink_prefs", MODE_PRIVATE);
        selectedLink = prefs.getString("selected_link", "wifi");
        String defaultLang = java.util.Locale.getDefault().getLanguage().startsWith("en") ? "en" : "es";
        isEn = "en".equals(prefs.getString("ui_lang", defaultLang));

        buildUi();
        etIp.setText(prefs.getString("pc_ip", ""));
        etPort.setText(String.valueOf(prefs.getInt("pc_port", 8765)));
        etPin.setText(prefs.getString("pc_pin", ""));
        updateLinkButtonsUi();

        if (!etIp.getText().toString().trim().isEmpty()) {
            refreshStatusAsync();
        } else {
            discoverPcAsync(false);
        }
    }

    private int dp(int v) {
        return (int) TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_DIP, v, getResources().getDisplayMetrics());
    }

    private GradientDrawable box(int bg, int stroke, int strokeDp, int radiusDp) {
        GradientDrawable gd = new GradientDrawable();
        gd.setColor(bg);
        gd.setCornerRadius(dp(radiusDp));
        if (strokeDp > 0) gd.setStroke(dp(strokeDp), stroke);
        return gd;
    }

    private GradientDrawable gradBox(int c1, int c2, int stroke, int strokeDp, int radiusDp) {
        GradientDrawable gd = new GradientDrawable(GradientDrawable.Orientation.LEFT_RIGHT, new int[]{c1, c2});
        gd.setCornerRadius(dp(radiusDp));
        if (strokeDp > 0) gd.setStroke(dp(strokeDp), stroke);
        return gd;
    }

    private void buildUi() {
        final ScrollView sv = new ScrollView(this);
        sv.setBackgroundColor(C_BG_MAIN);
        sv.setClipToPadding(false);
        sv.setFillViewport(true);

        final FrameLayout wrap = new FrameLayout(this);
        wrap.setBackgroundColor(C_BG_MAIN);

        final LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setPadding(dp(14), dp(14), dp(14), dp(20));
        int screenW = getResources().getDisplayMetrics().widthPixels;
        int maxW = dp(560);
        FrameLayout.LayoutParams rootLp = new FrameLayout.LayoutParams(
            screenW > maxW ? maxW : ViewGroup.LayoutParams.MATCH_PARENT,
            ViewGroup.LayoutParams.WRAP_CONTENT,
            Gravity.CENTER_HORIZONTAL);
        root.setLayoutParams(rootLp);
        wrap.addView(root);
        sv.addView(wrap);

        sv.setOnApplyWindowInsetsListener(new View.OnApplyWindowInsetsListener() {
            @Override
            public WindowInsets onApplyWindowInsets(View v, WindowInsets insets) {
                int top, bottom, left, right;
                if (Build.VERSION.SDK_INT >= 30) {
                    Insets bars = insets.getInsets(WindowInsets.Type.systemBars() | WindowInsets.Type.displayCutout());
                    top = bars.top;
                    bottom = bars.bottom;
                    left = bars.left;
                    right = bars.right;
                } else {
                    top = insets.getSystemWindowInsetTop();
                    bottom = insets.getSystemWindowInsetBottom();
                    left = insets.getSystemWindowInsetLeft();
                    right = insets.getSystemWindowInsetRight();
                }
                root.setPadding(left + dp(14), top + dp(14), right + dp(14), bottom + dp(20));
                return insets;
            }
        });

        // Header
        LinearLayout hdr = new LinearLayout(this);
        hdr.setOrientation(LinearLayout.HORIZONTAL);
        hdr.setGravity(Gravity.CENTER_VERTICAL);
        hdr.setPadding(dp(2), dp(2), dp(2), dp(14));

        TextView badge = new TextView(this);
        badge.setText("CYBERxSCRCPY // LINK");
        badge.setTextColor(Color.parseColor("#080B12"));
        badge.setTypeface(Typeface.DEFAULT_BOLD);
        badge.setTextSize(13);
        badge.setPadding(dp(10), dp(6), dp(10), dp(6));
        badge.setBackground(gradBox(C_YELLOW, C_CYAN, C_YELLOW, 0, 6));
        hdr.addView(badge);

        tvHostStatus = new TextView(this);
        tvHostStatus.setText(t("  Buscando PC...", "  Searching PC..."));
        tvHostStatus.setTextColor(C_MUTED);
        tvHostStatus.setTextSize(12.5f);
        tvHostStatus.setSingleLine(true);
        tvHostStatus.setEllipsize(TextUtils.TruncateAt.END);
        tvHostStatus.setPadding(dp(8), 0, dp(6), 0);
        tvHostStatus.setLayoutParams(new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));
        tvHostStatus.setGravity(Gravity.END);
        hdr.addView(tvHostStatus);

        TextView btnLang = new TextView(this);
        btnLang.setText(isEn ? "EN" : "ES");
        btnLang.setTextColor(C_CYAN);
        btnLang.setTypeface(Typeface.DEFAULT_BOLD);
        btnLang.setTextSize(11);
        btnLang.setPadding(dp(8), dp(4), dp(8), dp(4));
        btnLang.setBackground(box(C_BG_INPUT, C_BORDER, 1, 5));
        btnLang.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) {
                prefs.edit().putString("ui_lang", isEn ? "es" : "en").apply();
                recreate();
            }
        });
        hdr.addView(btnLang);
        root.addView(hdr);

        // Card 1: Laptop & Security
        LinearLayout c1 = makeCard(t("1. LAPTOP Y PIN DE SEGURIDAD", "1. PC & SECURITY PIN"));
        LinearLayout rowCreds = new LinearLayout(this);
        rowCreds.setOrientation(LinearLayout.HORIZONTAL);

        etIp = makeInput(t("IP PC (ej. 192.168.1.50)", "PC IP (e.g. 192.168.1.50)"), InputType.TYPE_CLASS_TEXT, 2.2f);
        etPort = makeInput(t("Puerto", "Port"), InputType.TYPE_CLASS_NUMBER, 0.9f);
        etPin = makeInput(t("PIN (6 dig)", "PIN (6 dig)"), InputType.TYPE_CLASS_NUMBER, 1.2f);
        rowCreds.addView(etIp);
        rowCreds.addView(spaceX(6));
        rowCreds.addView(etPort);
        rowCreds.addView(spaceX(6));
        rowCreds.addView(etPin);
        c1.addView(rowCreds);
        c1.addView(spaceY(8));

        LinearLayout rowFind = new LinearLayout(this);
        rowFind.setOrientation(LinearLayout.HORIZONTAL);
        Button btnFind = makeBtn(t("Buscar Laptop (Auto)", "Find PC (Auto)"), C_BG_INPUT, C_CYAN, C_CYAN, 1f);
        btnFind.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { discoverPcAsync(true); }
        });
        Button btnRefresh = makeBtn(t("Actualizar Estado", "Refresh Status"), C_BG_INPUT, C_TEXT, C_BORDER, 1f);
        btnRefresh.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { saveCreds(); refreshStatusAsync(); }
        });
        rowFind.addView(btnFind);
        rowFind.addView(spaceX(8));
        rowFind.addView(btnRefresh);
        c1.addView(rowFind);
        c1.addView(spaceY(8));

        LinearLayout rowChips = new LinearLayout(this);
        rowChips.setOrientation(LinearLayout.HORIZONTAL);
        tvUsbChip = makeChip("USB: --", C_MUTED);
        tvWifiChip = makeChip("WI-FI: --", C_MUTED);
        tvStreamChip = makeChip("PC: --", C_MUTED);
        rowChips.addView(tvUsbChip);
        rowChips.addView(spaceX(6));
        rowChips.addView(tvWifiChip);
        rowChips.addView(spaceX(6));
        rowChips.addView(tvStreamChip);
        c1.addView(rowChips);
        root.addView(c1);

        // Card 2: Choose connection mode
        LinearLayout c2 = makeCard(t("2. DECIDIR MODO DE CONEXION", "2. CHOOSE CONNECTION MODE"));
        LinearLayout rowModes = new LinearLayout(this);
        rowModes.setOrientation(LinearLayout.HORIZONTAL);
        btnModeUsb = makeBtn(t("CABLE USB", "USB CABLE"), C_BG_INPUT, C_TEXT, C_BORDER, 1f);
        ((LinearLayout.LayoutParams) btnModeUsb.getLayoutParams()).height = dp(50);
        btnModeUsb.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) {
                selectedLink = "usb";
                prefs.edit().putString("selected_link", "usb").apply();
                updateLinkButtonsUi();
                sendSimpleAction("only_usb", "Cambiando PC a Solo USB (-d)...");
            }
        });
        btnModeWifi = makeBtn(t("WI-FI (SIN CABLE)", "WI-FI (WIRELESS)"), C_BG_INPUT, C_TEXT, C_BORDER, 1f);
        ((LinearLayout.LayoutParams) btnModeWifi.getLayoutParams()).height = dp(50);
        btnModeWifi.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) {
                selectedLink = "wifi";
                prefs.edit().putString("selected_link", "wifi").apply();
                updateLinkButtonsUi();
                prepareWifiFromPhoneAsync();
            }
        });
        rowModes.addView(btnModeUsb);
        rowModes.addView(spaceX(8));
        rowModes.addView(btnModeWifi);
        c2.addView(rowModes);
        c2.addView(spaceY(8));

        LinearLayout rowWifiTools = new LinearLayout(this);
        rowWifiTools.setOrientation(LinearLayout.HORIZONTAL);
        Button btnDevOpts = makeBtn("Dep. Inalambrica", C_BG_INPUT, C_MUTED, C_BORDER, 1f);
        btnDevOpts.setTextSize(12f);
        btnDevOpts.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { openDeveloperSettings(); }
        });
        Button btnPairDlg = makeBtn("Emparejar Codigo", C_BG_INPUT, C_CYAN, C_BORDER, 1f);
        btnPairDlg.setTextSize(12f);
        btnPairDlg.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { showPairDialog(); }
        });
        rowWifiTools.addView(btnDevOpts);
        rowWifiTools.addView(spaceX(8));
        rowWifiTools.addView(btnPairDlg);
        c2.addView(rowWifiTools);
        root.addView(c2);

        // Card 3: Profile & Launch
        LinearLayout c3 = makeCard("3. MODO BASE Y TRANSMISION");
        profileList.add("1. Juegos (Max Fluidez)");
        profileList.add("2. Juegos Tactiles (Keymapper)");
        profileList.add("3. Juegos PC / Mando (UHID)");
        profileList.add("4. Uso Diario (Equilibrado)");
        profileList.add("5. Escritorio PC (16:9)");
        profileList.add("6. Webcam PC (Camara)");
        profileList.add("7. Wi-Fi (Inalambrico)");

        LinearLayout spWrap = new LinearLayout(this);
        spWrap.setOrientation(LinearLayout.HORIZONTAL);
        spWrap.setGravity(Gravity.CENTER_VERTICAL);
        spWrap.setBackground(box(C_BG_INPUT, C_BORDER, 1, 6));
        spWrap.setPadding(dp(8), dp(4), dp(12), dp(4));

        spProfiles = new Spinner(this);
        spProfiles.setBackgroundColor(Color.TRANSPARENT);
        spProfiles.setLayoutParams(new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));
        profileAdapter = new ArrayAdapter<String>(this, android.R.layout.simple_spinner_item, profileList) {
            @Override public View getView(int pos, View convertView, ViewGroup parent) {
                TextView tv = (TextView) super.getView(pos, convertView, parent);
                tv.setTextColor(C_TEXT);
                tv.setTextSize(14);
                return tv;
            }
            @Override public View getDropDownView(int pos, View convertView, ViewGroup parent) {
                TextView tv = (TextView) super.getDropDownView(pos, convertView, parent);
                tv.setBackgroundColor(C_BG_CARD);
                tv.setTextColor(C_TEXT);
                tv.setPadding(dp(12), dp(12), dp(12), dp(12));
                return tv;
            }
        };
        spProfiles.setAdapter(profileAdapter);
        spWrap.addView(spProfiles);

        TextView spArrow = new TextView(this);
        spArrow.setText("\u25BC");
        spArrow.setTextColor(C_CYAN);
        spArrow.setTextSize(12);
        spWrap.addView(spArrow);
        spWrap.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { spProfiles.performClick(); }
        });
        c3.addView(spWrap);
        c3.addView(spaceY(10));

        LinearLayout rowPlay = new LinearLayout(this);
        rowPlay.setOrientation(LinearLayout.HORIZONTAL);
        Button btnLaunch = makeBtn(t("TRANSMITIR EN PC", "START STREAM"), C_YELLOW, Color.parseColor("#080B12"), C_YELLOW, 1.5f);
        btnLaunch.setBackground(gradBox(C_YELLOW, C_CYAN, C_YELLOW, 1, 8));
        ((LinearLayout.LayoutParams) btnLaunch.getLayoutParams()).height = dp(52);
        btnLaunch.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { launchOnPcAsync(); }
        });

        Button btnStop = makeBtn(t("DETENER", "STOP"), C_BG_INPUT, C_ALERT, C_ALERT, 0.9f);
        ((LinearLayout.LayoutParams) btnStop.getLayoutParams()).height = dp(52);
        btnStop.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { sendSimpleAction("stop", "Deteniendo transmision..."); }
        });
        rowPlay.addView(btnLaunch);
        rowPlay.addView(spaceX(8));
        rowPlay.addView(btnStop);
        c3.addView(rowPlay);
        c3.addView(spaceY(8));

        Button btnRestartAdb = makeBtn("Reiniciar Servidor ADB en PC (si se traba)", C_BG_INPUT, C_MUTED, C_BORDER, 0f);
        btnRestartAdb.setTextSize(12);
        btnRestartAdb.setOnClickListener(new View.OnClickListener() {
            @Override public void onClick(View v) { sendSimpleAction("restart_adb", "Reiniciando servidor ADB en laptop..."); }
        });
        c3.addView(btnRestartAdb);
        root.addView(c3);

        // Log
        tvLog = new TextView(this);
        tvLog.setBackground(box(C_BG_INPUT, C_BORDER, 1, 6));
        tvLog.setPadding(dp(10), dp(10), dp(10), dp(10));
        tvLog.setTextColor(C_MUTED);
        tvLog.setTypeface(Typeface.MONOSPACE);
        tvLog.setTextSize(11.5f);
        tvLog.setText("Listo. Pulsa 'Buscar Laptop (Auto)' o escribe IP y PIN de CyberScrcpy.");
        root.addView(tvLog);

        setContentView(sv);

        Window win = getWindow();
        win.setStatusBarColor(C_BG_MAIN);
        win.setNavigationBarColor(C_BG_MAIN);
        if (Build.VERSION.SDK_INT >= 30) {
            WindowInsetsController wic = win.getInsetsController();
            if (wic != null) {
                wic.setSystemBarsAppearance(0,
                    WindowInsetsController.APPEARANCE_LIGHT_STATUS_BARS
                    | WindowInsetsController.APPEARANCE_LIGHT_NAVIGATION_BARS);
            }
        }
        sv.requestApplyInsets();
    }

    private LinearLayout makeCard(String title) {
        LinearLayout card = new LinearLayout(this);
        card.setOrientation(LinearLayout.VERTICAL);
        card.setBackground(box(C_BG_CARD, C_BORDER, 1, 8));
        card.setPadding(dp(12), dp(12), dp(12), dp(12));
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(
            ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        lp.bottomMargin = dp(12);
        card.setLayoutParams(lp);

        TextView tv = new TextView(this);
        tv.setText(title);
        tv.setTextColor(C_CYAN);
        tv.setTypeface(Typeface.DEFAULT_BOLD);
        tv.setTextSize(12);
        tv.setPadding(0, 0, 0, dp(8));
        card.addView(tv);
        return card;
    }

    private EditText makeInput(String hint, int inputType, float weight) {
        EditText et = new EditText(this);
        et.setHint(hint);
        et.setHintTextColor(C_MUTED);
        et.setTextColor(C_TEXT);
        et.setTextSize(13);
        et.setInputType(inputType);
        et.setSingleLine(true);
        et.setBackground(box(C_BG_INPUT, C_BORDER, 1, 6));
        et.setPadding(dp(10), dp(8), dp(10), dp(8));
        et.setLayoutParams(new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, weight));
        return et;
    }

    private Button makeBtn(String text, int bg, int fg, int stroke, float weight) {
        Button b = new Button(this);
        b.setText(text);
        b.setTextColor(fg);
        b.setTypeface(Typeface.DEFAULT_BOLD);
        b.setTextSize(12.5f);
        b.setAllCaps(false);
        b.setBackground(box(bg, stroke, 1, 7));
        b.setGravity(Gravity.CENTER);
        b.setPadding(dp(8), dp(6), dp(8), dp(6));
        if (weight > 0) {
            b.setLayoutParams(new LinearLayout.LayoutParams(0, dp(46), weight));
        } else {
            b.setLayoutParams(new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, dp(46)));
        }
        return b;
    }

    private TextView makeChip(String text, int color) {
        TextView tv = new TextView(this);
        tv.setText(text);
        tv.setTextColor(color);
        tv.setTypeface(Typeface.DEFAULT_BOLD);
        tv.setTextSize(11);
        tv.setGravity(Gravity.CENTER);
        tv.setBackground(box(C_BG_INPUT, color, 1, 6));
        tv.setPadding(dp(6), dp(6), dp(6), dp(6));
        tv.setLayoutParams(new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));
        return tv;
    }

    private View spaceX(int dpW) {
        View v = new View(this);
        v.setLayoutParams(new LinearLayout.LayoutParams(dp(dpW), 1));
        return v;
    }

    private View spaceY(int dpH) {
        View v = new View(this);
        v.setLayoutParams(new LinearLayout.LayoutParams(1, dp(dpH)));
        return v;
    }

    private void updateLinkButtonsUi() {
        boolean isWifi = "wifi".equals(selectedLink);
        btnModeUsb.setBackground(box(isWifi ? C_BG_INPUT : Color.parseColor("#18283A"), isWifi ? C_BORDER : C_CYAN, isWifi ? 1 : 2, 7));
        btnModeUsb.setTextColor(isWifi ? C_MUTED : C_CYAN);
        btnModeWifi.setBackground(box(isWifi ? Color.parseColor("#242214") : C_BG_INPUT, isWifi ? C_YELLOW : C_BORDER, isWifi ? 2 : 1, 7));
        btnModeWifi.setTextColor(isWifi ? C_YELLOW : C_MUTED);
    }

    private void saveCreds() {
        int port = 8765;
        try { port = Integer.parseInt(etPort.getText().toString().trim()); } catch (Exception ignored) {}
        prefs.edit()
            .putString("pc_ip", etIp.getText().toString().trim())
            .putInt("pc_port", port)
            .putString("pc_pin", etPin.getText().toString().trim())
            .apply();
    }

    private String getIp() { return etIp.getText().toString().trim(); }
    private int getPort() { try { return Integer.parseInt(etPort.getText().toString().trim()); } catch (Exception e) { return 8765; } }
    private String getPin() { return etPin.getText().toString().trim(); }

    private void setLog(final String msg) {
        ui.post(new Runnable() {
            @Override public void run() { tvLog.setText(msg); }
        });
    }

    private void discoverPcAsync(final boolean logError) {
        setLog("Buscando CyberScrcpy en la red Wi-Fi (UDP 8766)...");
        executor.execute(new Runnable() {
            @Override public void run() {
                WifiManager.MulticastLock lock = null;
                try {
                    WifiManager wm = (WifiManager) getApplicationContext().getSystemService(Context.WIFI_SERVICE);
                    if (wm != null) {
                        lock = wm.createMulticastLock("cyberlink_udp");
                        lock.setReferenceCounted(true);
                        lock.acquire();
                    }
                    final CyberHttpClient.DiscoveryResult res = CyberHttpClient.discoverPcOnLan(MainActivity.this);
                    ui.post(new Runnable() {
                        @Override public void run() {
                            etIp.setText(res.ip);
                            etPort.setText(String.valueOf(res.port));
                            tvHostStatus.setText("PC: " + res.host);
                            tvHostStatus.setTextColor(C_GREEN);
                            saveCreds();
                            setLog("Encontrada laptop '" + res.host + "' en " + res.ip + ":" + res.port + ". Escribe el PIN mostrado en la PC y pulsa Actualizar.");
                            if (!getPin().isEmpty()) refreshStatusAsync();
                        }
                    });
                } catch (final Exception ex) {
                    if (logError) {
                        setLog("No respondio broadcast UDP (revisa que CyberScrcpy.exe este abierto y el Firewall permitido en Windows). Puedes escribir la IP manual.");
                    } else {
                        ui.post(new Runnable() {
                            @Override public void run() {
                                tvHostStatus.setText("Sin IP configurada");
                                tvHostStatus.setTextColor(C_MUTED);
                            }
                        });
                    }
                } finally {
                    if (lock != null && lock.isHeld()) {
                        try { lock.release(); } catch (Exception ignored) {}
                    }
                }
            }
        });
    }

    private void refreshStatusAsync() {
        final String ip = getIp();
        final int port = getPort();
        final String pin = getPin();
        if (ip.isEmpty() || pin.isEmpty()) {
            tvHostStatus.setText("Falta IP o PIN");
            tvHostStatus.setTextColor(C_YELLOW);
            setLog("Falta IP de la PC o PIN de 6 digitos (ver pestana Conexion y Terminal en CyberScrcpy.exe).");
            return;
        }
        tvHostStatus.setText("Conectando...");
        tvHostStatus.setTextColor(C_CYAN);
        executor.execute(new Runnable() {
            @Override public void run() {
                try {
                    final JSONObject st = CyberHttpClient.getStatus(ip, port, pin);
                    ui.post(new Runnable() {
                        @Override public void run() {
                            applyStatusJson(st);
                        }
                    });
                } catch (final Exception ex) {
                    ui.post(new Runnable() {
                        @Override public void run() {
                            String msg = ex.getMessage() != null ? ex.getMessage() : "Sin respuesta";
                            boolean badPin = msg.contains("PIN") || msg.contains("401");
                            tvHostStatus.setText(badPin ? "PIN incorrecto" : "PC desconectada");
                            tvHostStatus.setTextColor(C_ALERT);
                            tvLog.setText("Error conectando con PC: " + msg);
                        }
                    });
                }
            }
        });
    }

    private void applyStatusJson(JSONObject st) {
        String host = st.optString("host", "PC");
        boolean usb = st.optBoolean("usbOnline", false);
        boolean wifi = st.optBoolean("wifiOnline", false);
        boolean offline = st.optBoolean("offline", false);
        boolean streaming = st.optBoolean("streaming", false);
        String conflict = st.optString("conflictWarning", "");
        String activeProf = st.optString("activeProfile", "");

        tvHostStatus.setText("Conectado: " + host);
        tvHostStatus.setTextColor(C_GREEN);

        styleChip(tvUsbChip, usb ? "USB: ONLINE" : (offline ? "USB: OFFLINE" : "USB: NO"), usb ? C_GREEN : (offline ? C_ALERT : C_MUTED));
        styleChip(tvWifiChip, wifi ? "WI-FI: ONLINE" : "WI-FI: OFF", wifi ? C_GREEN : C_MUTED);
        styleChip(tvStreamChip, streaming ? "EN VIVO" : "LISTO", streaming ? C_YELLOW : C_CYAN);

        JSONArray arr = st.optJSONArray("profiles");
        if (arr != null && arr.length() > 0) {
            profileList.clear();
            int selIdx = 0;
            for (int i = 0; i < arr.length(); i++) {
                String name = arr.optString(i);
                profileList.add(name);
                if (name.equals(activeProf)) selIdx = i;
            }
            profileAdapter.notifyDataSetChanged();
            spProfiles.setSelection(selIdx);
        }

        String msg = "Estado actualizado. IP telefono: " + CyberHttpClient.getLocalWifiIp(this);
        if (!conflict.isEmpty()) msg += "\nAVISO PC: Conflicto detectado (" + conflict + ")";
        setLog(msg);
    }

    private void styleChip(TextView tv, String text, int color) {
        tv.setText(text);
        tv.setTextColor(color);
        tv.setBackground(box(C_BG_INPUT, color, 1, 6));
    }

    private void prepareWifiFromPhoneAsync() {
        saveCreds();
        final String ip = getIp();
        final int port = getPort();
        final String pin = getPin();
        final String phoneIp = CyberHttpClient.getLocalWifiIp(this);
        if (ip.isEmpty() || pin.isEmpty()) { setLog("Configura primero IP y PIN."); return; }

        setLog("Preparando conexion Wi-Fi ADB (mDNS / TCP 5555) para IP " + phoneIp + "...");
        executor.execute(new Runnable() {
            @Override public void run() {
                try {
                    JSONObject body = new JSONObject();
                    body.put("action", "prepare_wifi");
                    body.put("phoneIp", phoneIp);
                    JSONObject res = CyberHttpClient.postAction(ip, port, pin, body);
                    setLog("Wi-Fi: " + res.optString("message", "OK"));
                    final JSONObject st = CyberHttpClient.getStatus(ip, port, pin);
                    ui.post(new Runnable() { @Override public void run() { applyStatusJson(st); } });
                } catch (Exception ex) {
                    setLog("Error preparando Wi-Fi: " + ex.getMessage());
                }
            }
        });
    }

    private void launchOnPcAsync() {
        saveCreds();
        final String ip = getIp();
        final int port = getPort();
        final String pin = getPin();
        final String phoneIp = CyberHttpClient.getLocalWifiIp(this);
        final String prof = spProfiles.getSelectedItem() != null ? spProfiles.getSelectedItem().toString() : "";
        if (ip.isEmpty() || pin.isEmpty()) { setLog("Configura primero IP y PIN."); return; }

        setLog("Enviando orden TRANSMITIR (" + selectedLink.toUpperCase() + " | " + prof + ")...");
        executor.execute(new Runnable() {
            @Override public void run() {
                try {
                    JSONObject body = new JSONObject();
                    body.put("action", "launch");
                    body.put("link", selectedLink);
                    body.put("profile", prof);
                    body.put("phoneIp", phoneIp);
                    JSONObject res = CyberHttpClient.postAction(ip, port, pin, body);
                    setLog(res.optString("message", "Transmitiendo..."));
                    Thread.sleep(1000);
                    final JSONObject st = CyberHttpClient.getStatus(ip, port, pin);
                    ui.post(new Runnable() { @Override public void run() { applyStatusJson(st); } });
                } catch (Exception ex) {
                    setLog("Error al iniciar: " + ex.getMessage());
                }
            }
        });
    }

    private void sendSimpleAction(final String action, final String statusMsg) {
        saveCreds();
        final String ip = getIp();
        final int port = getPort();
        final String pin = getPin();
        if (ip.isEmpty() || pin.isEmpty()) { setLog("Configura primero IP y PIN."); return; }

        setLog(statusMsg);
        executor.execute(new Runnable() {
            @Override public void run() {
                try {
                    JSONObject body = new JSONObject();
                    body.put("action", action);
                    JSONObject res = CyberHttpClient.postAction(ip, port, pin, body);
                    setLog(res.optString("message", "Completado."));
                    Thread.sleep(600);
                    final JSONObject st = CyberHttpClient.getStatus(ip, port, pin);
                    ui.post(new Runnable() { @Override public void run() { applyStatusJson(st); } });
                } catch (Exception ex) {
                    setLog("Error: " + ex.getMessage());
                }
            }
        });
    }

    private void openDeveloperSettings() {
        try {
            startActivity(new Intent(Settings.ACTION_APPLICATION_DEVELOPMENT_SETTINGS));
            setLog("Activa 'Depuracion inalambrica' y vuelve a CyberLink.");
        } catch (Exception ex) {
            setLog("No se pudo abrir Opciones de Desarrollador directo: " + ex.getMessage());
        }
    }

    private void showPairDialog() {
        LinearLayout lay = new LinearLayout(this);
        lay.setOrientation(LinearLayout.VERTICAL);
        lay.setPadding(dp(18), dp(12), dp(18), dp(8));

        final EditText etPairEp = new EditText(this);
        etPairEp.setHint("IP:Puerto de emparejar (ej. " + CyberHttpClient.getLocalWifiIp(this) + ":37123)");
        etPairEp.setText(CyberHttpClient.getLocalWifiIp(this) + ":");
        lay.addView(etPairEp);

        final EditText etPairCode = new EditText(this);
        etPairCode.setHint("Codigo Wi-Fi de 6 digitos");
        etPairCode.setInputType(InputType.TYPE_CLASS_NUMBER);
        lay.addView(etPairCode);

        new AlertDialog.Builder(this)
            .setTitle("Emparejar Depuracion Inalambrica")
            .setMessage("En Opciones de Desarrollador -> Depuracion inalambrica -> Emparejar con codigo:")
            .setView(lay)
            .setPositiveButton("Emparejar ahora", (dlg, w) -> {
                final String ep = etPairEp.getText().toString().trim();
                final String code = etPairCode.getText().toString().trim();
                final String ip = getIp();
                final int port = getPort();
                final String pin = getPin();
                setLog("Emparejando con " + ep + " via PC...");
                executor.execute(new Runnable() {
                    @Override public void run() {
                        try {
                            JSONObject body = new JSONObject();
                            body.put("action", "pair");
                            body.put("ipPort", ep);
                            body.put("code", code);
                            JSONObject res = CyberHttpClient.postAction(ip, port, pin, body);
                            setLog("Emparejamiento: " + res.optString("message", "OK"));
                        } catch (Exception ex) {
                            setLog("Error al emparejar: " + ex.getMessage());
                        }
                    }
                });
            })
            .setNegativeButton("Cancelar", null)
            .show();
    }
}
