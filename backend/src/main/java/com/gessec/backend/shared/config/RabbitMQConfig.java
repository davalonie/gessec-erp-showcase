package com.gessec.backend.shared.config;

import org.aopalliance.intercept.MethodInterceptor;
import org.springframework.amqp.core.Binding;
import org.springframework.amqp.core.BindingBuilder;
import org.springframework.amqp.core.DirectExchange;
import org.springframework.amqp.core.Queue;
import org.springframework.amqp.core.TopicExchange;
import org.springframework.amqp.rabbit.config.RetryInterceptorBuilder;
import org.springframework.amqp.rabbit.config.SimpleRabbitListenerContainerFactory;
import org.springframework.amqp.rabbit.connection.ConnectionFactory;
import org.springframework.amqp.rabbit.core.RabbitTemplate;
import org.springframework.amqp.rabbit.retry.RepublishMessageRecoverer;
import org.springframework.boot.amqp.autoconfigure.SimpleRabbitListenerContainerFactoryConfigurer;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

@Configuration
public class RabbitMQConfig {

    private static final String DLX = "gessec.alarmas.dlx";
    private static final String DLQ = "alarmas.dlq";
    private static final String FAILED_ROUTING_KEY = "alarmas.failed";

    @Bean
    public Queue alarmasQueue() {
        return new Queue("alarmas", true);
    }

    @Bean
    public TopicExchange amqTopicExchange() {
        return new TopicExchange("amq.topic");
    }

    @Bean
    public Binding alarmasBinding(Queue alarmasQueue, TopicExchange amqTopicExchange) {
        return BindingBuilder.bind(alarmasQueue).to(amqTopicExchange).with("alarmas");
    }

    @Bean
    public DirectExchange alarmasDeadLetterExchange() {
        return new DirectExchange(DLX, true, false);
    }

    @Bean
    public Queue alarmasDeadLetterQueue() {
        return new Queue(DLQ, true);
    }

    @Bean
    public Binding alarmasDeadLetterBinding(Queue alarmasDeadLetterQueue,
                                            DirectExchange alarmasDeadLetterExchange) {
        return BindingBuilder.bind(alarmasDeadLetterQueue)
                .to(alarmasDeadLetterExchange)
                .with(FAILED_ROUTING_KEY);
    }

    @Bean
    public MethodInterceptor alarmasRetryInterceptor(RabbitTemplate rabbitTemplate) {
        RepublishMessageRecoverer recoverer =
                new RepublishMessageRecoverer(rabbitTemplate, DLX, FAILED_ROUTING_KEY);

        return RetryInterceptorBuilder.stateless()
                .maxRetries(3)
                .backOffOptions(1_000, 5.0, 15_000)
                .recoverer(recoverer)
                .build();
    }

    @Bean
    public SimpleRabbitListenerContainerFactory rabbitListenerContainerFactory(
            SimpleRabbitListenerContainerFactoryConfigurer configurer,
            ConnectionFactory connectionFactory,
            MethodInterceptor alarmasRetryInterceptor) {
        SimpleRabbitListenerContainerFactory factory = new SimpleRabbitListenerContainerFactory();
        configurer.configure(factory, connectionFactory);
        factory.setAdviceChain(alarmasRetryInterceptor);
        factory.setDefaultRequeueRejected(false);
        return factory;
    }
}
