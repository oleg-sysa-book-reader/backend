using MassTransit;

namespace BookReader.AILearningProcessor.Consumers
{
    public class AiImportWordsConsumerDefinition : ConsumerDefinition<AiImportWordsConsumer>
    {
        public AiImportWordsConsumerDefinition()
        {
            EndpointName = "import-learning-words";
        }
    }
}
