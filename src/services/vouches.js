// Sends vouches from one Discord channel to the reviews on the Artemis website.
// Railway > Variables:
//   VOUCH_CHANNEL_ID   the channel people vouch in
//   VOUCH_KEY          a long random password, the same one as in Cloudflare. Never write it in this file: this repo is public.
//   REVIEWS_URL        the address of the artemis-reviews Worker
//   VOUCH_IMPORT=on    optional: also sends the last 100 messages that are already in the channel
// Without the first three, nothing happens.
import { logger } from '../utils/logger.js';

const MAX = 600;
const TRIES = 3;

function settings() {
  const channel = process.env.VOUCH_CHANNEL_ID?.trim();
  const key = process.env.VOUCH_KEY?.trim();
  const url = process.env.REVIEWS_URL?.trim().replace(/\/+$/, '');
  return channel && key && /^https?:\/\//.test(url ?? '') ? { channel, key, url } : null;
}

/** True for the vouch channel, and for threads or forum posts inside it. */
export const isVouchChannel = (channelId, parentId) => {
  const s = settings();
  return !!s && (channelId === s.channel || parentId === s.channel);
};

/** Where vouches go, or null while the settings are missing. */
export const vouchChannelId = () => settings()?.channel ?? null;

/** Stars only when someone really gave a rating. A vouch without one never gets a made-up score. */
export function readStars(text) {
  const outOf = text.match(/(?<![\d.\/])(\d{1,2})\s*(?:\/|out of)\s*(5|10)(?![\d.\/])/i);
  if (outOf) {
    const n = Number(outOf[1]);
    const max = Number(outOf[2]);
    if (n > max) return null;
    return Math.max(1, Math.round((n / max) * 5));
  }
  const words = text.match(/(?<![\d.])([1-5])\s*[- ]?\s*stars?\b/i);
  if (words) return Number(words[1]);
  const icons = (text.match(/⭐|🌟|★/gu) ?? []).length;
  return icons >= 2 && icons <= 5 ? icons : null; // one star on its own is usually decoration
}

/** Good and bad vouches both count. Questions and chatter don't. */
export function isVouch(text) {
  if (readStars(text) !== null) return true;
  if (text.trim().endsWith('?')) return false;
  return /\bvouch(?:ed|es|ing)?\b/i.test(text) || /(?:^|\s)[+-]\s?rep\b/i.test(text);
}

/** What the website shows: no pings, no links, no Discord emoji codes. */
export function cleanText(text) {
  const clean = text
    .replace(/<a?:\w+:\d+>/g, '')
    .replace(/<(?:@[!&]?|#)\d+>/g, '')
    .replace(/<\/[^>]+>|<t:[^>]+>/g, '')
    .replace(/@(everyone|here)\b/g, '')
    .replace(/\[([^\]]+)\]\(\s*<?https?:[^)]*\)/gi, '$1')
    .replace(/https?:\/\/\S+|\bwww\.\S+|\bdiscord\.gg\/\S+/gi, '')
    .replace(/\|\||\*\*|__|~~|`+/g, '')
    .replace(/^\s*(?:#{1,3}|>|-#)\s+/gm, '')
    .replace(/[^\S\n]+/g, ' ')
    .replace(/ ?\n ?/g, '\n')
    .replace(/\n{3,}/g, '\n\n')
    .trim();
  const letters = [...clean];
  return letters.length > MAX ? `${letters.slice(0, MAX - 1).join('')}…` : clean;
}

async function call(method, body) {
  const { url, key } = settings();
  for (let attempt = 1; ; attempt++) {
    let problem;
    try {
      const response = await fetch(`${url}/vouches`, {
        method,
        headers: { 'X-Vouch-Key': key, ...(body ? { 'Content-Type': 'application/json' } : {}) },
        body: body && JSON.stringify(body),
        signal: AbortSignal.timeout(10_000),
      });
      const answer = await response.json().catch(() => ({}));
      if (response.ok) return answer;
      problem = new Error(answer.error || `the website answered ${response.status}`);
      if (response.status < 500 && response.status !== 429) throw Object.assign(problem, { final: true });
    } catch (error) {
      if (error.final) throw error;
      problem = error;
    }
    if (attempt === TRIES) throw problem;
    await new Promise((done) => setTimeout(done, attempt * 2000));
  }
}

// One at a time and in order, so a quick edit or delete can never overtake the vouch itself.
let line = Promise.resolve();
const inOrder = (work) => {
  const result = line.then(work);
  line = result.catch(() => {});
  return result;
};

const isPerson = (message) => !!message.guild && !message.author.bot && !message.webhookId && !message.system;

/** Puts one vouch on the website. The answer is { ok: true }, or why it isn't shown. */
const put = ({ message, user, roles, stars, text, made, edited = null }) => call('POST', {
  message,
  user: user.id,
  name: user.globalName || user.username,
  avatar: user.avatar,
  roles,
  stars,
  text,
  made,
  edited,
});

/** For /vouch. */
export const publishVouch = (vouch) => inOrder(() => put(vouch));

/** Sends one message to the website. Returns true when it's shown there. */
export const sendVouch = (message, { react = true } = {}) => inOrder(async () => {
  if (!isPerson(message)) return false;
  const words = message.content ?? '';
  const text = cleanText(words);
  if (!isVouch(words) || !text) return false;
  const member = message.member ?? (await message.guild.members.fetch(message.author.id).catch(() => null));
  const answer = await put({
    message: message.id,
    user: message.author,
    roles: member ? [...member.roles.cache.keys()] : [],
    stars: readStars(words),
    text,
    made: message.createdTimestamp,
    edited: message.editedTimestamp,
  });
  if (!answer.ok) {
    logger.info(`Vouch ${message.id} not shown on the website: posted by ${answer.why === 'owner' ? 'an owner' : 'a blocked account'}`);
    return false;
  }
  if (react) await message.react('✅').catch(() => {}); // only a sign that it worked
  return true;
});

export const dropVouches = (ids) => inOrder(() => call('DELETE', { messages: ids }));

/** An edited message is read again from Discord. If it stopped being a vouch, it leaves the website. */
export async function editVouch(client, channelId, messageId) {
  const channel = await client.channels.fetch(channelId);
  const message = await channel.messages.fetch({ message: messageId, force: true });
  if (!isPerson(message)) return;
  if (isVouch(message.content) && cleanText(message.content)) await sendVouch(message);
  else await dropVouches([messageId]);
}

/** After a restart: sends what was posted while the bot was offline. */
export async function catchUp(client, ready = async () => {}) {
  const s = settings();
  if (!s) {
    logger.info('Vouches are off. Set VOUCH_CHANNEL_ID, VOUCH_KEY and REVIEWS_URL in Railway to turn them on.');
    return;
  }
  const channel = await client.channels.fetch(s.channel).catch(() => null);
  if (!channel) {
    logger.warn("Vouches: the bot can't see the channel in VOUCH_CHANNEL_ID.");
    return;
  }
  await ready(channel);
  const { message: last } = await call('GET'); // also proves the key and the address work
  logger.info(`Vouches are on for #${channel.name}`);
  if (!channel.messages) return; // a forum: its posts are handled as they come in
  const everything = process.env.VOUCH_IMPORT?.trim().toLowerCase() === 'on';
  if (!everything && !last) return;
  const found = await channel.messages.fetch(everything ? { limit: 100 } : { limit: 100, after: last });
  let sent = 0;
  for (const message of [...found.values()].reverse()) {
    if (await sendVouch(message, { react: !everything })) sent++;
  }
  if (sent) logger.info(`Vouches: sent ${sent} from the channel to the website`);
}
