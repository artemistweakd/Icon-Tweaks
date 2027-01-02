// Ready-made posts for /artemis post. Change the text, prices and links here.
export const SITE_URL = 'https://artemistweaks.com';
export const DISCORD_URL = 'https://discord.gg/atweaks';
export const PREMIUM_URL = `${SITE_URL}/#premium`;
export const ULTIMATE_URL = `${SITE_URL}/#ultimate`;
export const ZERO_DELAY_URL = `${SITE_URL}/#zero-delay`;

const PREMIUM_PRICE = '$14.99';
const ULTIMATE_PRICE = '$29.99';
const ULTIMATE_TWEAKS = 48;
const ZERO_DELAY_PRICE = '$9.99';
const ZERO_DELAY_TWEAKS = 84;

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

export const zeroDelayEmbed = () => ({
  color: 0x2b2d31,
  author: { name: 'Artemis Zero Delay' },
  title: `⚡ Artemis Zero Delay: ${ZERO_DELAY_PRICE} lifetime`,
  url: ZERO_DELAY_URL,
  description: [
    'Want **lower input delay** and a more responsive PC, without the full Artemis Tweaks app?',
    '',
    '**Artemis Zero Delay** is a small, separate app. In one click it changes the Windows settings that can slow down your mouse, keyboard and USB.',
  ].join('\n'),
  fields: [
    {
      name: '🎯 What you get',
      value: [
        `• ⚡ **${ZERO_DELAY_TWEAKS} input delay tweaks** for mouse, keyboard, USB, power and games`,
        '• 🖱️ One click to turn them on, one click to undo',
        '• 🔁 Can turn tweaks back on if Windows switches them off',
        '• 🚀 Can start with Windows and hide by the clock',
      ].join('\n'),
    },
    {
      name: '💰 Lifetime access',
      value: `**${ZERO_DELAY_PRICE}** one time. No subscription.\nNot included in Premium or Ultimate.`,
    },
    { name: '👉 Get it', value: `⚡ **Zero Delay:** ${ZERO_DELAY_URL}\nLog in with this Discord account so you get your role.` },
  ],
  footer: { text: 'Artemis Tweaks' },
  timestamp: new Date().toISOString(),
});
