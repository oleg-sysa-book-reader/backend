using BookReader.Core.Constants;
using MassTransit;

namespace BookReader.AILearningProcessor.Consumers
{
    public class AiLearningConsumerDefinition : ConsumerDefinition<AiLearningConsumer>
    {
        public AiLearningConsumerDefinition()
        {
            EndpointName = QueueNames.AI_LEARNING_PROCESSING;
        }
    }
}
