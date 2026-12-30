import { Events } from 'discord.js';
import { logger } from '../utils/logger.js';
import { cardOwner } from '../commands/Artemis/modules/vouchCommand.js';
import { dropVouches, editVouch, isVouchChannel } from '../services/vouches.js';

// Discord's own notices are used here, because discord.js only reports edits and deletes
// for messages it has seen since the bot started. Old vouches have to work too.
export default {
  name: Events.Raw,
  async execute(packet, shardId, client) {
    const { t: type, d: data } = packet;
    if (!['MESSAGE_UPDATE', 'MESSAGE_DELETE', 'MESSAGE_DELETE_BULK', 'MESSAGE_REACTION_ADD'].includes(type)) return;
    if (type === 'MESSAGE_REACTION_ADD' && data.emoji?.name !== '❌') return;
    if (!isVouchChannel(data.channel_id, client.channels.cache.get(data.channel_id)?.parentId)) return;
    try {
      if (type === 'MESSAGE_REACTION_ADD') {
        // Only the person who wrote it can remove a /vouch card this way. Deleting it takes it off the website too.
        const channel = await client.channels.fetch(data.channel_id);
        const message = await channel.messages.fetch(data.message_id);
        if (message.author.id === client.user.id && cardOwner(message) === data.user_id) await message.delete();
      } else if (type === 'MESSAGE_DELETE') await dropVouches([data.id]);
      else if (type === 'MESSAGE_DELETE_BULK') await dropVouches(data.ids);
      else if (data.edited_timestamp && !data.author?.bot) await editVouch(client, data.channel_id, data.id);
    } catch (error) {
      logger.error(`Vouch change didn't reach the website: ${error.message}`);
    }
  },
};
