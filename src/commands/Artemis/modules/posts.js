// Ready-made posts for /artemis post. Change the text, prices and links here.
export const PREMIUM_URL = 'https://icontweaks.mysellauth.com/product/icon-tweaks-premium-lifetime';
export const ULTIMATE_URL = 'https://icontweaks.mysellauth.com/product/icon-tweaks-free-version';

const PREMIUM_PRICE = '$14.99';
const ULTIMATE_PRICE = '$24.99';
const ULTIMATE_TWEAKS = 48;

export const plansEmbed = () => ({
  color: 0x2b2d31,
  author: { name: 'Artemis Network' },
  title: '🚀 Artemis Tweaks Premium & Ultimate',
  description: [
    'Want higher FPS, smoother frame times and lower input delay from the PC you already have?',
    '',
    '**Artemis Tweaks** puts Windows, network, input, GPU and power tuning in one app. Every change is backed up and can be undone. Not ready to buy? The **Free** plan is yours when you join the server.',
  ].join('\n'),
  fields: [
    {
      name: '🆓 Free vs. 💎 Premium vs. 👑 Ultimate',
      value: [
        '• **Free:** gaming tweaks and one-click optimize, clean up, startup apps and a PC health check.',
        `• **Premium (${PREMIUM_PRICE}):** every page in the app (see below).`,
        `• **Ultimate (${ULTIMATE_PRICE}):** everything in Premium, plus ${ULTIMATE_TWEAKS} Ultimate-only tweaks.`,
      ].join('\n'),
    },
    {
      name: '💎 What\'s in Premium',
      value: [
        '• 🤖 **AI assistant** that tweaks your PC for you',
        '• 🌐 **Ping reducer**',
        '• ⚙️ **Performance, System, Services** and **Background & updates** tweaks',
        '• ⌨️ **Keyboard & mouse** tweaks and polling rate test',
        '• 🎮 **Controller** tweaks and controller test',
        '• 🧩 **Macros**: drag edit and instant build',
        '• 🔧 **Overclock & tuning**: GPU, affinity and stability test',
        '• ⚡ **BIOS & power** tweaks, including the ATweaks power plan',
        '• 🎯 **Game profiles** and **Game Mode sessions**',
        '• 🧹 **Debloat Windows**, **Privacy** and **Customize**',
      ].join('\n'),
    },
    {
      name: '👑 What Ultimate adds',
      value: [
        '• Everything in Premium',
        `• ${ULTIMATE_TWEAKS} extra tweaks for people who want to go further, like faster game focus, full CPU speed for input, keeping your fast CPU cores awake, and turning off background services you don't use (printer, phone, wallet, push notifications and more)`,
        '• Every Ultimate tweak can be undone too',
      ].join('\n'),
    },
    {
      name: '💰 Lifetime access',
      value: `**Premium:** ${PREMIUM_PRICE} • **Ultimate:** ${ULTIMATE_PRICE}\nOne-time payment. No subscription.`,
    },
    { name: '👉 Get it', value: `💎 **Premium:** ${PREMIUM_URL}\n👑 **Ultimate:** ${ULTIMATE_URL}` },
  ],
  footer: { text: 'Artemis Tweaks' },
  timestamp: new Date().toISOString(),
});
