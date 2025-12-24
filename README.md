# Gozon HW4

Проект состоит из двух микросервисов (Orders и Payments), API-шлюза и простенького фронтенда. 
Сервисы обмениваются событиями через брокер сообщений и обеспечивают обработку платежей при сбоях.

## Run

```bash
docker compose up --build
```

Gateway: http://localhost:8080  
Frontend: http://localhost:8081  

Swagger:
- Orders: http://localhost:8080/swagger/orders
- Payments: http://localhost:8080/swagger/payments

Все запросы требуют заголовок:

X-User-Id: <id пользователя>

Payments

POST /api/payments/accounts - создать счёт

POST /api/payments/accounts/topup - пополнить

GET /api/payments/accounts/balance - баланс

Orders

POST /api/orders/orders - создать заказ

GET /api/orders/orders - список

GET /api/orders/orders/{id} - статус

## Сценарий оплаты заказа

Пользователь создаёт заказ.
OrdersService в одной транзакции создаёт заказ и пишет событие в Transactional Outbox.

OrdersService публикует событие OrderCreated в брокер.

PaymentsService принимает событие через Transactional Inbox.
Создаёт запись операции оплаты.

PaymentsService пытается списать деньги:

если счёта нет -> отказ;
если средств недостаточно -> отказ;
если всё ок -> уменьшение баланса.

Во всех случаях в outbox пишется PaymentResult.

OrdersService принимает PaymentResult и обновляет статус заказа:

Finished - если оплата прошла;
Cancelled - если нет.