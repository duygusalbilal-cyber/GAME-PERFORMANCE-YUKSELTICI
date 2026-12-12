import 'dart:io';
import 'dart:math';
import 'package:flutter/material.dart';
import 'package:flutter/scheduler.dart';

void main() => runApp(MaterialApp(
  debugShowCheckedModeBanner: false,
  theme: ThemeData.dark().copyWith(scaffoldBackgroundColor: const Color(0xff0e131e)),
  home: const Pulse(),
));

const mint = Color(0xff5bebc3);

class Pulse extends StatefulWidget {
  const Pulse({super.key});
  @override
  State<Pulse> createState() => _PulseState();
}

class _PulseState extends State<Pulse> with SingleTickerProviderStateMixin, WidgetsBindingObserver {
  late final Ticker ticker;
  final samples = <int>[];
  final history = <String>[];
  int last = 0;
  String frames = 'Hazır', network = 'Ölçülmedi', tip = '';
  bool busy = false;
  double hz = 60;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    ticker = createTicker(tick);
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state != AppLifecycleState.resumed && ticker.isActive) {
      ticker.stop();
      setState(() => frames = 'Test kesildi');
    }
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    ticker.dispose();
    super.dispose();
  }

  void tick(Duration time) {
    final us = time.inMicroseconds;
    if (us > last) samples.add(us - last);
    last = us;
    setState(() {
      if (us < 10000000) {
        frames = '${10 - time.inSeconds} sn';
        return;
      }
      ticker.stop();
      samples.sort();
      final fps = samples.length * 1000000 / us;
      final p95 = samples[(samples.length * .95).ceil() - 1] / 1000;
      frames = '${fps.toStringAsFixed(1)} FPS • P95 ${p95.toStringAsFixed(1)} ms';
      tip = p95 > 1500 / hz
        ? 'Kare süreleri dalgalı. Oyunda gölgeleri azaltıp daha düşük, sabit bir FPS sınırı deneyin.'
        : 'Test akıcı geçti. Oyunda ekran hızını aşmayan bir FPS sınırı deneyin.';
      history.insert(0, frames);
    });
  }

  Future<void> ping() async {
    setState(() { busy = true; network = 'Bağlanıyor…'; });
    final times = <int>[];
    for (var n = 0; n < 5; n++) {
      final watch = Stopwatch()..start();
      try {
        final socket = await Socket.connect('1.1.1.1', 443, timeout: const Duration(seconds: 3));
        times.add(watch.elapsedMilliseconds);
        socket.destroy();
      } on SocketException { continue; }
      if (!mounted) return;
    }
    if (!mounted) return;
    times.sort();
    setState(() {
      busy = false;
      network = times.isEmpty ? 'Bağlantı kurulamadı' :
        'Medyan ${times[times.length ~/ 2]} ms • ${times.length}/5 başarılı';
      history.insert(0, network);
    });
  }

  Widget tile(String title, String value, String info, String action, VoidCallback? run) =>
    Card(color: const Color(0xff1e2739), child: Padding(padding: const EdgeInsets.all(20),
      child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
        Text(title, style: const TextStyle(color: mint, letterSpacing: 2)),
        const SizedBox(height: 12),
        Text(value, style: const TextStyle(fontSize: 23, fontWeight: FontWeight.bold)),
        const SizedBox(height: 10), Text(info), const SizedBox(height: 14),
        FilledButton(style: FilledButton.styleFrom(backgroundColor: mint, foregroundColor: Colors.black), onPressed: run, child: Text(action)),
      ])));

  @override
  Widget build(BuildContext context) {
    hz = View.of(context).display.refreshRate;
    final locked = busy || ticker.isActive;
    return Scaffold(body: SafeArea(child: ListView(padding: const EdgeInsets.all(18), children: [
      const Text('PULSE  /  MOBİL', style: TextStyle(fontSize: 28, fontWeight: FontWeight.bold)),
      Text('${Platform.operatingSystem.toUpperCase()}   •   ${hz.round()} Hz   •   ${Platform.numberOfProcessors} mantıksal çekirdek'),
      const SizedBox(height: 16),
      if (ticker.isActive) CustomPaint(size: const Size(double.infinity, 150), painter: Orbit(last)),
      tile('AKICILIK', frames, '10 saniyelik PulseDesk animasyonu. Oyun içi FPS ölçmez.\n$tip', 'Testi başlat',
        locked ? null : () { samples.clear(); last = 0; tip = ''; ticker.start(); }),
      tile('AĞ', network, 'Cloudflare 1.1.1.1 adresine 5 TCP bağlantısı kurar. Oyun sunucusu gecikmesi farklı olabilir.', 'Gecikmeyi ölç', locked ? null : ping),
      const SizedBox(height: 16),
      const Text('OTURUM GEÇMİŞİ', style: TextStyle(color: mint)),
      for (final item in history.take(8)) Padding(padding: const EdgeInsets.only(top: 8), child: Text(item)),
    ])));
  }
}

class Orbit extends CustomPainter {
  Orbit(this.time);
  final int time;
  @override
  void paint(Canvas canvas, Size size) {
    final paint = Paint()..color = mint;
    for (var i = 0; i < 650; i++) {
      final a = i * 2.4 + time * .000002 * (1 + i % 4);
      final r = sqrt(i / 650);
      canvas.drawCircle(Offset(size.width * (.5 + .47 * r * cos(a)), 75 + 70 * r * sin(a)), 1.7, paint);
    }
  }
  @override
  bool shouldRepaint(Orbit oldDelegate) => oldDelegate.time != time;
}
