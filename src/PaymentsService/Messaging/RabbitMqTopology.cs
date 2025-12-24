using RabbitMQ.Client;

namespace PaymentsService.Messaging;

public sealed class RabbitMqTopology
{
    public const string OrdersExchange = "orders.exchange";
    public const string PaymentsExchange = "payments.exchange";
    public const string OrderCreatedRoutingKey = "order.created";
    public const string PaymentResultRoutingKey = "payment.result";
    public const string PaymentsOrderCreatedQueue = "payments.order-created";
    public const string OrdersPaymentResultQueue = "orders.payment-result";

    public void EnsureOrdersPublisherTopology(IModel channel)
    {
        channel.ExchangeDeclare(OrdersExchange, ExchangeType.Direct, durable: true, autoDelete: false);
    }

    public void EnsurePaymentsPublisherTopology(IModel channel)
    {
        channel.ExchangeDeclare(PaymentsExchange, ExchangeType.Direct, durable: true, autoDelete: false);
    }

    public void EnsurePaymentsConsumerTopology(IModel channel)
    {
        channel.ExchangeDeclare(OrdersExchange, ExchangeType.Direct, durable: true, autoDelete: false);
        channel.QueueDeclare(PaymentsOrderCreatedQueue, durable: true, exclusive: false, autoDelete: false);
        channel.QueueBind(PaymentsOrderCreatedQueue, OrdersExchange, OrderCreatedRoutingKey);
    }

    public void EnsureOrdersConsumerTopology(IModel channel)
    {
        channel.ExchangeDeclare(PaymentsExchange, ExchangeType.Direct, durable: true, autoDelete: false);
        channel.QueueDeclare(OrdersPaymentResultQueue, durable: true, exclusive: false, autoDelete: false);
        channel.QueueBind(OrdersPaymentResultQueue, PaymentsExchange, PaymentResultRoutingKey);
    }
}
