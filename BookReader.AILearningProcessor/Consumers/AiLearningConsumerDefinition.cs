using MassTransit;

namespace BookReader.AILearningProcessor.Consumers
{
    public class AiLearningConsumerDefinition : ConsumerDefinition<AiLearningConsumer>
    {
        public AiLearningConsumerDefinition()
        {
            EndpointName = "ai-learning-processing";
        }
    }
}
