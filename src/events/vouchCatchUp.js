import { Events } from 'discord.js';
import { logger } from '../utils/logger.js';
import { catchUp } from '../services/vouches.js';
import { addVouchCommand } from '../commands/Artemis/modules/vouchCommand.js';

export default {
  name: Events.ClientReady,
  once: true,
  async execute(readyClient, client) {
    try {
      await catchUp(client, async (channel) => {
        try {
          await addVouchCommand(client, channel.guild);
        } catch (error) {
          logger.error(`/vouch couldn't be added: ${error.message}`);
        }
      });
    } catch (error) {
      logger.error(`Vouches aren't working: ${error.message}`);
    }
  },
};
