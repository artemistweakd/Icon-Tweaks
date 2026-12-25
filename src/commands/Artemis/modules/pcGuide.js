// The answers behind /artemis term, myth, service, reapply and console. Edit the text freely; each list can have up to 25 entries.

export const TERMS = [
  { id: 'fps', name: 'FPS', text: 'Frames per second: how many pictures your PC draws each second. More FPS looks smoother and shows your input sooner.' },
  { id: 'frametime', name: 'Frame time', text: 'How long one frame takes, in milliseconds. 60 FPS is 16.7 ms, 144 FPS is 6.9 ms and 240 FPS is 4.2 ms. Even frame times feel smooth. Uneven ones feel like stutter, even at high FPS.' },
  { id: 'lows', name: '1% lows', text: 'Your FPS during the slowest 1% of frames. If your average is high but your 1% lows are bad, you notice stutter. The usual causes are the CPU, RAM or background apps.' },
  { id: 'inputlag', name: 'Input delay', text: 'The time between moving your mouse and seeing it on screen. FPS, V-Sync, your monitor and in-game settings matter most.' },
  { id: 'reflex', name: 'NVIDIA Reflex and AMD Anti-Lag', text: 'Settings that stop frames queuing up before your graphics card draws them. If your game has one, turn it on. It\'s one of the biggest input delay wins there is.' },
  { id: 'xmp', name: 'XMP and EXPO', text: 'A BIOS setting that runs your RAM at the speed on the box. Without it, RAM runs at a slower default speed. If your PC gets unstable, turn it back off.' },
  { id: 'dualchannel', name: 'Dual channel', text: 'Two matching RAM sticks working together, in the right slots (usually the 2nd and 4th from the CPU). It can give clearly more FPS than one stick, mostly when the CPU is the limit.' },
  { id: 'bottleneck', name: 'Bottleneck', text: 'The part that limits your FPS. If your GPU is near 99% used, the GPU is the limit, which is normal. If it\'s much lower with no FPS cap, it\'s usually the CPU or RAM.' },
  { id: 'vsync', name: 'V-Sync', text: 'Matches FPS to your monitor to stop tearing, but adds input delay. With G-Sync or FreeSync you usually don\'t need it in games.' },
  { id: 'vrr', name: 'G-Sync and FreeSync', text: 'Your monitor changes its refresh rate to match your FPS, so there\'s no tearing and little extra delay. Cap your FPS a few below your monitor\'s Hz to stay in range.' },
  { id: 'polling', name: 'Polling rate', text: 'How often your mouse reports to your PC. 1000 Hz is once every millisecond and plenty for nearly everyone. 4000 to 8000 Hz uses more CPU and can lower FPS on slower PCs.' },
  { id: 'throttling', name: 'Thermal throttling', text: 'Your CPU or GPU slowing down because it\'s too hot. Clean out dust, check your fans and check the thermal paste.' },
  { id: 'dpc', name: 'DPC latency', text: 'How long Windows is held up by drivers. Spikes cause sound crackles and stutter. LatencyMon shows which driver is behind it.' },
  { id: 'hags', name: 'Hardware-accelerated GPU scheduling', text: 'Lets your graphics card manage its own work queue. NVIDIA frame generation needs it. Otherwise the change is small, so try it both ways.' },
  { id: 'ping', name: 'Ping', text: 'The time for data to reach the game server and come back. Distance to the server sets the lowest you can get. Tweaks can fix spikes, not distance.' },
  { id: 'bufferbloat', name: 'Bufferbloat', text: 'Ping that jumps while someone downloads or uploads, because your router queues too much. Smart queue or QoS settings on the router fix it.' },
];

export const MYTHS = [
  { id: 'timerres', name: 'Timer resolution at 0.5 ms', verdict: '⚠️ Mostly not worth it', text: 'Games already ask Windows for a fast timer while they run. Since Windows 10 version 2004, one app\'s request no longer changes the timer for every other app either, so many of these tools do nothing for your game.' },
  { id: 'hpet', name: 'Turning off HPET', verdict: '⚠️ Leave it alone', text: 'Windows normally uses a faster timer already. Forcing timers with bcdedit commands can cause stutter or timing problems. If you ran one, undo it.' },
  { id: 'cores', name: 'Setting the number of processors in msconfig', verdict: '❌ Doesn\'t help', text: 'Windows already uses all your cores. That box can only limit how many it uses, for testing. Leave it unticked.' },
  { id: 'ramcleaner', name: 'RAM cleaners', verdict: '❌ Usually makes things worse', text: 'Windows keeps useful things in spare memory and gives it back when a game needs it. Emptying it forces everything to load again, which can cause stutter.' },
  { id: 'nagle', name: 'Turning off Nagle\'s algorithm (TcpAckFrequency)', verdict: '⚠️ Only for a few games', text: 'It only affects TCP. Most shooters use UDP, so nothing changes. It can help some games that use TCP, such as certain MMOs.' },
  { id: 'dns', name: 'Changing DNS to lower ping', verdict: '❌ Doesn\'t lower in-game ping', text: 'DNS only looks up addresses. It can make websites open a little sooner, but once you\'re in a match it isn\'t used.' },
  { id: 'qos', name: 'Freeing the "20% reserved bandwidth"', verdict: '❌ Myth', text: 'Windows doesn\'t hold back 20% of your internet. That limit only counts when an app asks for priority, and the bandwidth is free to use the rest of the time.' },
  { id: 'gamemode', name: 'Game Mode', verdict: '✅ Leave it on', text: 'It stops Windows Update installing drivers and restarting while you play. The FPS gain is small, but it rarely hurts on an updated Windows.' },
  { id: 'accel', name: 'Turning off mouse acceleration', verdict: '✅ Worth it', text: 'The same hand movement always moves the same distance, so your aim is easier to repeat. Games with raw input ignore the setting anyway.' },
  { id: 'powerplan', name: 'High performance power plans', verdict: '✅ Can help', text: 'They stop your PC saving power between bursts of work, which can smooth frame times. The FPS gain is usually small. Your PC uses more power and laptops run hotter.' },
  { id: 'defender', name: 'Turning off Windows Defender for FPS', verdict: '❌ Don\'t', text: 'The gain is tiny and your PC loses its protection. If scans slow down a game, let them run at another time instead.' },
  { id: 'debloatscripts', name: 'Random debloat scripts from videos', verdict: '⚠️ Risky', text: 'Many remove things Windows, the Store or anti-cheat needs, with no way back. Make a restore point first, and only use tools that can undo what they change.' },
  { id: 'regclean', name: 'Registry cleaners', verdict: '❌ Doesn\'t help', text: 'Leftover registry entries don\'t slow your PC down. Removing the wrong one can break apps.' },
];

export const SERVICES = [
  { id: 'xbox', name: 'Xbox services', verdict: '⚠️ Only if you don\'t use Xbox', text: 'Game Pass, Xbox sign-in and some Microsoft Store games stop working without them.' },
  { id: 'spooler', name: 'Print Spooler', verdict: '✅ Fine if you never print', text: 'Printing, including "Print to PDF", stops until you turn it back on.' },
  { id: 'search', name: 'Windows Search', verdict: '⚠️ Think first', text: 'Your PC does less in the background, but searching files gets slower.' },
  { id: 'sysmain', name: 'SysMain (Superfetch)', verdict: '⚠️ Usually leave it on', text: 'It loads apps you use often ahead of time. Only try turning it off if it keeps your disk or CPU busy.' },
  { id: 'diagtrack', name: 'Telemetry (DiagTrack)', verdict: '✅ Fine to turn off', text: 'It sends usage data to Microsoft. Games don\'t need it. Expect more privacy, not more FPS.' },
  { id: 'update', name: 'Windows Update', verdict: '❌ Don\'t turn it off', text: 'You\'d miss security fixes. Set active hours or pause updates for a week instead.' },
  { id: 'defender', name: 'Windows Defender', verdict: '❌ Don\'t turn it off', text: 'It protects your PC, and turning it off hardly changes FPS.' },
  { id: 'firewall', name: 'Windows Firewall', verdict: '❌ Don\'t turn it off', text: 'It also breaks Store apps and some games. If a game is blocked, allow that one game.' },
  { id: 'bluetooth', name: 'Bluetooth', verdict: '⚠️ Only if you don\'t use it', text: 'Wireless headsets, mice and controllers that use Bluetooth stop working.' },
  { id: 'fax', name: 'Fax', verdict: '✅ Fine to turn off', text: 'Nothing changes unless you send faxes from your PC.' },
  { id: 'remotereg', name: 'Remote Registry', verdict: '✅ Fine to turn off', text: 'It lets other computers change your registry. Home PCs don\'t need it, and it\'s normally off already.' },
  { id: 'werror', name: 'Windows Error Reporting', verdict: '✅ Fine to turn off', text: 'Crash reports stop being sent. You also lose some details that help find out why something crashed.' },
];

export const AFTER_UPDATE = [
  'Big Windows updates can put settings back to normal. Check these:',
  '',
  '**1.** Restart once more, so the update really finishes.',
  '**2.** Make a restore point: press Start, type **restore point**, open it and click **Create**.',
  '**3.** Open **Artemis Tweaks** and turn on anything that\'s gone off. Zero Delay users: **Keep tweaks applied** does this for you.',
  '**4.** Check your refresh rate in **Settings > System > Display > Advanced display**.',
  '**5.** Check your graphics driver version. Windows sometimes installs its own.',
  '**6.** If games got worse and nothing else helps, you can remove the update in **Settings > Windows Update > Update history > Uninstall updates**.',
].join('\n');

export const CONSOLE = [
  '• **Game Mode on your TV:** the biggest win. It turns off picture processing that adds a lot of delay.',
  '• **120 Hz:** turn it on in the console\'s video settings if your TV or monitor supports it, then pick performance mode in the game.',
  '• **VRR:** turn it on if your screen supports it, for less tearing without extra delay.',
  '• **Use a cable:** Ethernet gives steadier ping than Wi-Fi.',
  '• **Close other downloads:** pause game updates while you play.',
  '• **Pick the closest server** if the game lets you choose.',
  '',
  'Changing DNS or MTU won\'t lower your ping in a match.',
].join('\n');
