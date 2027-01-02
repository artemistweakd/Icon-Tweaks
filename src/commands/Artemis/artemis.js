// /artemis: the intro post, saved PC specs and straight answers about tweaking.
// It's one command with parts because Discord allows 100 commands per bot and this bot has 99 others.
import { ChannelType, SlashCommandBuilder, MessageFlags, PermissionFlagsBits } from 'discord.js';
import { logger } from '../../utils/logger.js';
import { SITE_URL, PREMIUM_URL, ULTIMATE_URL, ZERO_DELAY_URL, plansEmbed, zeroDelayEmbed } from './modules/posts.js';
import { TERMS, MYTHS, SERVICES, AFTER_UPDATE, CONSOLE } from './modules/pcGuide.js';

const WHITE = 0xffffff;

const prefix = (guildId) => `pcspecs:${guildId}:`;
const choices = (list) => list.map((item) => ({ name: item.name, value: item.id }));
const find = (list, id) => list.find((item) => item.id === id);
// Plain objects on purpose: this bot's EmbedBuilder removes emoji and footers.
const card = (title, description, extra = {}) => ({ color: WHITE, title, description, ...extra });
const clean = (text) => text.replace(/[`*_~|<>@\n]/g, ' ').replace(/\s+/g, ' ').trim();
const same = (text) => text.toLowerCase().replace(/\b(intel|amd|nvidia|geforce|radeon|core|ryzen \d(?= )|processor|graphics|cpu|gpu)\b/g, '').replace(/[^a-z0-9]/g, '');

function rigLines(rig) {
  return [
    `• **CPU:** ${rig.cpu}`,
    `• **GPU:** ${rig.gpu}`,
    `• **RAM:** ${rig.ram} GB${rig.speed ? ` at ${rig.speed} MT/s` : ''}`,
    rig.board && `• **Motherboard:** ${rig.board}`,
    rig.hz && `• **Monitor:** ${rig.hz} Hz`,
  ].filter(Boolean).join('\n');
}

function rigTips(rig) {
  const tips = [];
  if (rig.ram < 16) tips.push('Less than 16 GB of RAM is a common cause of stutter in newer games. It\'s often the best upgrade for the money.');
  if (rig.speed && [2133, 2400, 2666, 4800].includes(rig.speed)) tips.push(`${rig.speed} MT/s is a default speed. If your RAM is sold as faster, turn on XMP or EXPO in your BIOS.`);
  if (!rig.speed) tips.push('Check your RAM speed in Task Manager > Performance > Memory. If it\'s lower than what you bought, turn on XMP or EXPO in your BIOS.');
  if (rig.hz && rig.hz > 60) tips.push(`Make sure Windows really uses ${rig.hz} Hz: Settings > System > Display > Advanced display.`);
  return tips.map((tip) => `• ${tip}`).join('\n');
}

function explainEmbed(client) {
  const status = process.env.STATUS_CHANNEL_ID?.trim();
  const fields = [
    {
      name: '🖥️ Your PC',
      value: [
        '• `/artemis specs`: save your PC and get quick tips for it',
        '• `/artemis rig`: show your PC, or someone else\'s',
        '• `/artemis twins`: find people here with the same CPU or GPU',
        '• `/artemis forget`: delete your saved PC',
      ].join('\n'),
    },
    {
      name: '🔧 Tweaking, explained',
      value: [
        '• `/artemis myth`: does that popular tweak really work?',
        '• `/artemis service`: is it safe to turn off this Windows service?',
        '• `/artemis term`: XMP, 1% lows, frame time and more in plain words',
        '• `/artemis reapply`: what to check after a Windows update',
        '• `/artemis console`: lower delay on PS5 and Xbox',
      ].join('\n'),
    },
    {
      name: '💬 Around the server',
      value: [
        '• `/rank` and `/leaderboard`: your level and the top members',
        '• `/play`: music in a voice channel',
        '• `/report`: tell the staff about a problem',
        '• `/help`: every other command',
      ].join('\n'),
    },
    {
      name: '⚡ Get Artemis Tweaks',
      value: `💎 [Premium](${PREMIUM_URL})  •  👑 [Ultimate](${ULTIMATE_URL})  •  ⚡ [Zero Delay](${ZERO_DELAY_URL})\n🌐 [artemistweaks.com](${SITE_URL})`,
    },
  ];
  if (/^\d+$/.test(status ?? '')) {
    fields.push({ name: '📡 Is the bot online?', value: `Check <#${status}>. 🟢 is online, 🔴 is offline or restarting.` });
  }
  return card(
    `⚡ Meet ${client.user.username}`,
    'I look after this server and help you get more out of your PC. Save your specs, check a tweak before you try it, and see what a setting really does.',
    { fields, thumbnail: { url: client.user.displayAvatarURL({ size: 256 }) }, footer: { text: 'Artemis Tweaks • Type / to see every command' } },
  );
}

const text = (option, name, description, required = false) => option.setName(name).setDescription(description).setRequired(required).setMaxLength(60);

class UserError extends Error {}

/** Reads a post saved from Discohook: { content, embeds }. */
async function readPostFile(file) {
  if (file.size > 100_000) throw new UserError('That file is too big. Use a post saved from Discohook, or the .json file I gave you.');
  const reply = await fetch(file.url, { signal: AbortSignal.timeout(10_000) });
  if (!reply.ok) throw new UserError('I couldn\'t download that file. Try again.');
  let data;
  try {
    data = JSON.parse((await reply.text()).replace(/^\uFEFF/, ''));
  } catch {
    throw new UserError('That isn\'t a valid .json file. If you edited it, check you didn\'t delete a quote or a comma.');
  }
  data = data?.messages?.[0]?.data ?? data;
  const embeds = Array.isArray(data?.embeds) ? data.embeds.slice(0, 10) : [];
  const content = typeof data?.content === 'string' ? data.content.slice(0, 2000) : '';
  if (!embeds.length && !content) throw new UserError('There\'s no post in that file.');
  return { content, embeds };
}

const parts = {
  /** Staff only: the bot posts a message, or updates one it posted before. */
  async post(interaction, client) {
    if (!interaction.memberPermissions?.has(PermissionFlagsBits.ManageGuild)) {
      await interaction.reply({ content: 'Only staff with **Manage Server** can post as the bot.', flags: MessageFlags.Ephemeral });
      return;
    }
    await interaction.deferReply({ flags: MessageFlags.Ephemeral });
    try {
      const o = interaction.options;
      const what = o.getString('what');
      const file = o.getAttachment('file');
      if (what === 'file' && !file) throw new UserError('Add your .json file in the **file** box.');
      const body = what === 'file'
        ? await readPostFile(file)
        : { content: '', embeds: [what === 'plans' ? plansEmbed() : what === 'zero' ? zeroDelayEmbed() : explainEmbed(client)] };

      const link = o.getString('update');
      if (link) {
        const ids = link.match(/channels\/(\d+)\/(\d+)\/(\d+)/);
        if (!ids || ids[1] !== interaction.guildId) throw new UserError('In **update**, paste the link of a post in this server: right-click it, then Copy Message Link.');
        const channel = await client.channels.fetch(ids[2]);
        const old = await channel.messages.fetch(ids[3]);
        if (old.author.id !== client.user.id) throw new UserError('I can only change my own posts, not webhook posts. Leave **update** empty to make a new one.');
        await old.edit({ ...body, allowedMentions: { parse: [] } });
        await interaction.editReply({ content: `Updated: ${old.url}` });
        return;
      }

      const ping = o.getBoolean('ping-everyone') === true;
      if (ping && !interaction.memberPermissions.has(PermissionFlagsBits.MentionEveryone)) throw new UserError('You don\'t have permission to ping everyone.');
      const text = body.content.replace(/@(everyone|here)/g, '').trim();
      const channel = o.getChannel('channel') ?? interaction.channel;
      const sent = await channel.send({
        content: `${ping ? '@everyone ' : ''}${text}`.trim(),
        embeds: body.embeds,
        allowedMentions: { parse: ping ? ['everyone'] : [] },
      });
      await interaction.editReply({ content: `Posted: ${sent.url}` });
    } catch (error) {
      let reason;
      if (error instanceof UserError) reason = error.message;
      else if ([50001, 50013].includes(error.code)) reason = 'I\'m not allowed to post there. Give me **View Channel**, **Send Messages** and **Embed Links** in that channel.';
      else if (error.code === 10008) reason = 'I couldn\'t find that post.';
      else if (error.code === 50035) reason = 'Discord didn\'t accept that post. Part of it is probably too long or empty.';
      else throw error;
      await interaction.editReply({ content: reason });
    }
  },

  async explain(interaction, client) {
    // Staff post it for everyone; anyone else sees it privately, so it can't be used to spam.
    const staff = interaction.memberPermissions?.has(PermissionFlagsBits.ManageGuild);
    await interaction.reply({ embeds: [explainEmbed(client)], ...(staff ? {} : { flags: MessageFlags.Ephemeral }) });
  },

  async specs(interaction, client) {
    const o = interaction.options;
    const rig = {
      cpu: clean(o.getString('cpu')),
      gpu: clean(o.getString('gpu')),
      ram: o.getInteger('ram'),
      speed: o.getInteger('ram-speed'),
      board: clean(o.getString('motherboard') ?? ''),
      hz: o.getInteger('monitor-hz'),
    };
    if (!rig.cpu || !rig.gpu) {
      await interaction.reply({ content: 'Write a real CPU and GPU name, like i5-14400F and RTX 5060.', flags: MessageFlags.Ephemeral });
      return;
    }
    await client.db.set(prefix(interaction.guildId) + interaction.user.id, rig);
    const tips = rigTips(rig);
    await interaction.reply({
      embeds: [card('🖥️ Your PC is saved', rigLines(rig), {
        fields: tips ? [{ name: '💡 Worth checking', value: tips }] : [],
        footer: { text: 'People in this server can see it. Delete it with /artemis forget' },
      })],
      flags: MessageFlags.Ephemeral,
    });
  },

  async rig(interaction, client) {
    const user = interaction.options.getUser('user') ?? interaction.user;
    const rig = await client.db.get(prefix(interaction.guildId) + user.id);
    if (!rig?.cpu) {
      await interaction.reply({
        content: user.id === interaction.user.id ? 'You haven\'t saved your PC yet. Use `/artemis specs`.' : 'They haven\'t saved their PC.',
        flags: MessageFlags.Ephemeral,
      });
      return;
    }
    await interaction.reply({ embeds: [card(`🖥️ ${user.displayName ?? user.username}'s PC`, rigLines(rig))] });
  },

  async twins(interaction, client) {
    const start = prefix(interaction.guildId);
    const mine = await client.db.get(start + interaction.user.id);
    if (!mine?.cpu) {
      await interaction.reply({ content: 'Save your PC first with `/artemis specs`.', flags: MessageFlags.Ephemeral });
      return;
    }
    await interaction.deferReply({ flags: MessageFlags.Ephemeral });
    const listed = await client.db.list(start);
    const keys = Array.isArray(listed) ? listed.map((k) => (typeof k === 'string' ? k : k.key)) : Object.keys(listed ?? {});
    const found = [];
    for (const key of keys) {
      const id = key.slice(start.length);
      if (id === interaction.user.id || !/^\d+$/.test(id)) continue;
      const rig = await client.db.get(key);
      if (!rig?.cpu) continue;
      const match = [same(rig.cpu) === same(mine.cpu) && 'CPU', same(rig.gpu) === same(mine.gpu) && 'GPU'].filter(Boolean);
      if (match.length) found.push({ match, line: `• <@${id}>: same ${match.join(' and ')} (${rig.cpu}, ${rig.gpu})` });
      if (found.length >= 200) break;
    }
    found.sort((a, b) => b.match.length - a.match.length);
    await interaction.editReply({
      embeds: [card('👯 PC twins', found.length ? found.slice(0, 15).map((f) => f.line).join('\n') : 'Nobody here has saved the same CPU or GPU yet.')],
    });
  },

  async forget(interaction, client) {
    await client.db.delete(prefix(interaction.guildId) + interaction.user.id);
    await interaction.reply({ content: 'Your saved PC is deleted.', flags: MessageFlags.Ephemeral });
  },

  async term(interaction) {
    const term = find(TERMS, interaction.options.getString('word'));
    await interaction.reply({ embeds: [card(`📖 ${term.name}`, term.text)] });
  },

  async myth(interaction) {
    const myth = find(MYTHS, interaction.options.getString('tweak'));
    await interaction.reply({ embeds: [card(`🔍 ${myth.name}`, `**${myth.verdict}**\n\n${myth.text}`)] });
  },

  async service(interaction) {
    const service = find(SERVICES, interaction.options.getString('name'));
    await interaction.reply({ embeds: [card(`⚙️ ${service.name}`, `**${service.verdict}**\n\n${service.text}`)] });
  },

  async reapply(interaction) {
    await interaction.reply({ embeds: [card('🔁 After a Windows update', AFTER_UPDATE)] });
  },

  async console(interaction) {
    await interaction.reply({ embeds: [card('🎮 Lower delay on PS5 and Xbox', CONSOLE)] });
  },
};

export default {
  data: new SlashCommandBuilder()
    .setName('artemis')
    .setDescription('What this bot can do, your PC specs and straight answers about tweaks')
    .setDMPermission(false)
    .addSubcommand((s) => s.setName('explain').setDescription('What this bot can do'))
    .addSubcommand((s) => s.setName('post').setDescription('Staff: post a message as the bot')
      .addStringOption((o) => o.setName('what').setDescription('Which post').setRequired(true).addChoices(
        { name: 'Premium & Ultimate', value: 'plans' },
        { name: 'Zero Delay', value: 'zero' },
        { name: 'Bot intro', value: 'explain' },
        { name: 'My own .json file', value: 'file' },
      ))
      .addChannelOption((o) => o.setName('channel').setDescription('Leave empty for this channel').addChannelTypes(ChannelType.GuildText, ChannelType.GuildAnnouncement))
      .addAttachmentOption((o) => o.setName('file').setDescription('Your .json file, if you picked that'))
      .addBooleanOption((o) => o.setName('ping-everyone').setDescription('Notify the whole server'))
      .addStringOption((o) => o.setName('update').setDescription('Link to one of my posts, to change it instead of making a new one')))
    .addSubcommand((s) => s.setName('specs').setDescription('Save your PC and get quick tips')
      .addStringOption((o) => text(o, 'cpu', 'Like i5-14400F', true))
      .addStringOption((o) => text(o, 'gpu', 'Like RTX 5060', true))
      .addIntegerOption((o) => o.setName('ram').setDescription('How many GB').setRequired(true).setMinValue(2).setMaxValue(1024))
      .addIntegerOption((o) => o.setName('ram-speed').setDescription('In MT/s, like 3200 or 6000').setMinValue(800).setMaxValue(12000))
      .addStringOption((o) => text(o, 'motherboard', 'Like B760 Gaming Plus'))
      .addIntegerOption((o) => o.setName('monitor-hz').setDescription('Like 144 or 240').setMinValue(30).setMaxValue(1000)))
    .addSubcommand((s) => s.setName('rig').setDescription('Show a saved PC').addUserOption((o) => o.setName('user').setDescription('Leave empty for yours')))
    .addSubcommand((s) => s.setName('twins').setDescription('Find people here with your CPU or GPU'))
    .addSubcommand((s) => s.setName('forget').setDescription('Delete your saved PC'))
    .addSubcommand((s) => s.setName('myth').setDescription('Does that popular tweak really work?')
      .addStringOption((o) => o.setName('tweak').setDescription('Pick one').setRequired(true).addChoices(...choices(MYTHS))))
    .addSubcommand((s) => s.setName('service').setDescription('Is it safe to turn off this Windows service?')
      .addStringOption((o) => o.setName('name').setDescription('Pick one').setRequired(true).addChoices(...choices(SERVICES))))
    .addSubcommand((s) => s.setName('term').setDescription('PC words explained simply')
      .addStringOption((o) => o.setName('word').setDescription('Pick one').setRequired(true).addChoices(...choices(TERMS))))
    .addSubcommand((s) => s.setName('reapply').setDescription('What to check after a Windows update'))
    .addSubcommand((s) => s.setName('console').setDescription('Lower delay on PS5 and Xbox')),
  category: 'Artemis',

  async execute(interaction, guildConfig, client = interaction.client) {
    try {
      await parts[interaction.options.getSubcommand()](interaction, client);
    } catch (error) {
      logger.error('Artemis command error:', error);
      const reply = { content: 'Something went wrong. Try again in a minute.', flags: MessageFlags.Ephemeral };
      await (interaction.deferred ? interaction.editReply({ content: reply.content }) : interaction.reply(reply)).catch(() => {});
    }
  },
};
