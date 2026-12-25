// Live status post: one message that the bot keeps editing.
// Set STATUS_CHANNEL_ID (Railway > Variables) to the channel's ID. Without it, nothing happens.
// Optional: STATUS_NAME changes the name shown (normally the bot's own name).
// The embeds are plain objects on purpose: this bot's EmbedBuilder removes emoji, footers and timestamps.
import fs from 'node:fs';
import { logger } from '../utils/logger.js';

const EVERY = 30_000;
const FOOTER = 'Live status'; // also how the bot finds its old post after a restart
const UNKNOWN_MESSAGE = 10008;

let message = null;
let timer = null;
let current = Promise.resolve();
let stopping = false;

const nameOf = (client) => process.env.STATUS_NAME?.trim() || client.user.username;
const mb = (bytes) => `${(bytes / 1024 / 1024).toFixed(1)} MB`;

function memoryLimit() {
  for (const file of ['/sys/fs/cgroup/memory.max', '/sys/fs/cgroup/memory/memory.limit_in_bytes']) {
    try {
      const n = Number(fs.readFileSync(file, 'utf8').trim());
      if (n > 0 && n < 2 ** 40) return n;
    } catch {
      // Not in a container with a limit.
    }
  }
  return 0;
}

function uptime(seconds) {
  const d = Math.floor(seconds / 86400);
  const h = Math.floor((seconds % 86400) / 3600);
  const m = Math.floor((seconds % 3600) / 60);
  return `${d}d ${h}h ${m}m`;
}

function onlineEmbed(client) {
  const limit = memoryLimit();
  const ping = client.ws.ping >= 0 ? `${Math.round(client.ws.ping)} ms` : 'measuring…';
  const degraded = client.db?.getStatus?.().isDegraded ?? true;
  return {
    color: degraded ? 0xf59e0b : 0x22c55e,
    title: `${degraded ? '🟡' : '🟢'} ${nameOf(client)} — ONLINE`,
    description: [
      '• **Status:** `ONLINE` ✅',
      `• **API ping:** \`${ping}\``,
      `• **Uptime:** \`${uptime(process.uptime())}\``,
      `• **Memory:** \`${mb(process.memoryUsage().rss)}${limit ? ` / ${mb(limit)}` : ''}\``,
      `• **Database:** \`${degraded ? 'NOT CONNECTED' : 'CONNECTED'}\` ${degraded ? '⚠️' : '✅'}`,
      `• **Commands:** \`${client.commands?.size ?? 0}\``,
      `• **Last heartbeat:** <t:${Math.floor(Date.now() / 1000)}:R>`,
      `*(updates every ${EVERY / 1000}s. If the heartbeat is minutes old, the bot is down.)*`,
    ].join('\n'),
    footer: { text: FOOTER },
    timestamp: new Date().toISOString(),
  };
}

function offlineEmbed(client) {
  return {
    color: 0xef4444,
    title: `🔴 ${nameOf(client)} — OFFLINE`,
    description: 'The bot is restarting or has been stopped.',
    footer: { text: FOOTER },
    timestamp: new Date().toISOString(),
  };
}

async function show(client, embed) {
  if (!message) {
    const channel = await client.channels.fetch(process.env.STATUS_CHANNEL_ID.trim());
    const recent = await channel.messages.fetch({ limit: 50 });
    message = recent.find((m) => m.author.id === client.user.id && m.embeds[0]?.footer?.text === FOOTER) ?? null;
    if (!message) {
      message = await channel.send({ embeds: [embed] });
      return;
    }
  }
  await message.edit({ embeds: [embed] });
}

async function update(client) {
  if (stopping || !client.isReady()) return;
  try {
    await show(client, onlineEmbed(client));
  } catch (error) {
    if (error.code === UNKNOWN_MESSAGE) {
      message = null; // Someone deleted the post: make a new one next time.
    } else {
      logger.warn(`[status] Couldn't update the status post: ${error.message}`);
    }
  }
}

export function startStatusPost(client) {
  if (timer) return;
  if (!process.env.STATUS_CHANNEL_ID?.trim()) {
    logger.warn('[status] STATUS_CHANNEL_ID is not set, so there is no status post.');
    return;
  }
  const tick = () => {
    // One update at a time, even if Discord is slow.
    current = current.then(() => update(client));
  };
  tick();
  timer = setInterval(tick, EVERY);
}

/** Marks the post OFFLINE. Never takes more than 4 seconds and never throws, so it can't hold up a shutdown. */
export async function stopStatusPost(client) {
  if (!timer || stopping) return;
  stopping = true;
  clearInterval(timer);
  try {
    await Promise.race([
      current.then(() => show(client, offlineEmbed(client))),
      new Promise((resolve) => setTimeout(resolve, 4000)),
    ]);
  } catch {
    // The bot is closing anyway.
  }
}
