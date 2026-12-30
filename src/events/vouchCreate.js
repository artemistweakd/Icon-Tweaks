import { Events } from 'discord.js';
import { logger } from '../utils/logger.js';
import { isVouchChannel, sendVouch } from '../services/vouches.js';

export default {
  name: Events.MessageCreate,
  async execute(message) {
    if (!isVouchChannel(message.channelId, message.channel?.parentId)) return;
    try {
      await sendVouch(message);
    } catch (error) {
      logger.error(`Vouch ${message.id} didn't reach the website: ${error.message}`);
    }
  },
};
