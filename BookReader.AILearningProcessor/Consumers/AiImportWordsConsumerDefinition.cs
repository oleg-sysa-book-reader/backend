using BookReader.Core.Constants;
using MassTransit;

namespace BookReader.AILearningProcessor.Consumers
{
    public class AiImportWordsConsumerDefinition : ConsumerDefinition<AiImportWordsConsumer>
    {
        public AiImportWordsConsumerDefinition()
        {
            EndpointName = QueueNames.IMPORT_LEARNING_WORDS;
        }
    }
}
