// /vouch: posts a vouch card in the vouch channel and shows it on the website.
// This bot already has 100 commands, the most Discord allows for a bot. Server commands are counted separately,
// so this one is added to your server when the bot starts (see events/vouchCatchUp.js) instead of with the others.
// Its data has no toJSON on purpose: that keeps the normal command loader from counting it as number 101.
import { MessageFlags } from 'discord.js';
import { logger } from '../../../utils/logger.js';
import { cleanText, dropVouches, publishVouch, vouchChannelId } from '../../../services/vouches.js';

const PURPLE = 0xa62bff;
const WAIT = 60_000;
const lastUse = new Map();

export const vouchData = {
  name: 'vouch',
  description: 'Leave a review of Artemis. It also shows on our website.',
  options: [
    {
      type: 4,
      name: 'stars',
      description: 'How many stars?',
      required: true,
      choices: [5, 4, 3, 2, 1].map((n) => ({ name: `${'⭐'.repeat(n)} ${n}/5`, value: n })),
    },
    { type: 3, name: 'review', description: 'How did it go? Good or bad, both help.', required: true, min_length: 3, max_length: 600 },
  ],
};

// The profile link also tells the bot whose card it is, even after a restart.
const card = (user, stars, text) => ({
  color: PURPLE,
  author: {
    name: user.globalName || user.username,
    icon_url: user.displayAvatarURL({ size: 128 }),
    url: `https://discord.com/users/${user.id}`,
  },
  title: `${'★'.repeat(stars)}${'☆'.repeat(5 - stars)}  ${stars}/5`,
  description: text,
  footer: { text: 'Posted with /vouch' },
  timestamp: new Date().toISOString(),
});

export const cardOwner = (message) => message.embeds?.[0]?.footer?.text === 'Posted with /vouch'
  ? message.embeds[0].author?.url?.match(/users\/(\d+)$/)?.[1] ?? null
  : null;

const command = {
  data: { name: vouchData.name, description: vouchData.description },
  category: 'Artemis',
  slashOnly: true,

  async execute(interaction, guildConfig, client = interaction.client) {
    await interaction.deferReply({ flags: MessageFlags.Ephemeral });
    const say = (content) => interaction.editReply({ content });

    const channelId = vouchChannelId();
    if (!channelId) return say('Vouches aren\'t set up yet.');
    const waited = Date.now() - (lastUse.get(interaction.user.id) ?? 0);
    if (waited < WAIT) return say(`Wait ${Math.ceil((WAIT - waited) / 1000)} seconds before you vouch again.`);
    const stars = interaction.options.getInteger('stars');
    const text = cleanText(interaction.options.getString('review'));
    if (text.length < 3) return say('Write a few words about how it went. Links and pings are removed.');

    let sent;
    try {
      const channel = await client.channels.fetch(channelId);
      sent = await channel.send({ embeds: [card(interaction.user, stars, text)], allowedMentions: { parse: [] } });
    } catch (error) {
      logger.error(`/vouch can't post in the vouch channel: ${error.message}`);
      return say('I can\'t post in the vouch channel. Staff: give me **View Channel**, **Send Messages** and **Embed Links** there.');
    }

    // The card only stays when the website took it, so the two never disagree.
    const undo = () => sent.delete().catch(() => {});
    let answer;
    try {
      const member = await interaction.guild.members.fetch(interaction.user.id);
      answer = await publishVouch({
        message: sent.id, user: interaction.user, roles: [...member.roles.cache.keys()], stars, text, made: sent.createdTimestamp,
      });
    } catch (error) {
      logger.error(`/vouch didn't reach the website: ${error.message}`);
      await undo();
      await dropVouches([sent.id]).catch(() => {}); // in case it did arrive and only the answer got lost
      return say('I couldn\'t save your vouch right now. Try again in a few minutes.');
    }
    if (!answer.ok) {
      await undo();
      return say(answer.why === 'owner' ? 'Owners can\'t vouch for their own app.' : 'This account can\'t vouch.');
    }
    lastUse.set(interaction.user.id, Date.now());
    return say(`Thanks! Your vouch is up: ${sent.url}\nIt's on our website too, with your name and picture. To remove it from both, react to it with ❌.`);
  },
};

export default command;

/** Adds /vouch to the server the vouch channel is in. Running it again just updates it. */
export async function addVouchCommand(client, guild) {
  client.commands.set(vouchData.name, command);
  await guild.commands.create(vouchData);
  logger.info(`/vouch is ready in ${guild.name}`);
}
