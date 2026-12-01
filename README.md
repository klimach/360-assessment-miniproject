# 360° Assessment

Навчальний вебзастосунок для оцінювання співробітників за методом 360°.

Задачі та прогрес — у [GitHub Project](https://github.com/users/klimach/projects/2) та [Issues](https://github.com/klimach/360-assessment-miniproject/issues).

Health check: http://localhost:8080/health
Swagger UI: http://localhost:8080/swagger

## Автентифікація

`POST /api/auth/login` з `{ "email", "password" }` повертає JWT (термін дії 8 год). Ключ підпису задається в `.env` змінною `Jwt__Key` (щонайменше 32 символи).

## Демо-користувачі

Створюються автоматично під час першого старту Backend. Паролі задаються в `.env`: `Seed__AdminPassword` для Admin і `Seed__EmployeePassword` для решти.

| Ім'я | Email | Роль | Керівник |
|---|---|---|---|
| Світлана | `svitlana@demo.local` | Admin | — |
| Олена | `olena@demo.local` | Employee | — |
| Андрій | `andrii@demo.local` | Employee | Олена |
| Марія | `maria@demo.local` | Employee | Олена |
| Іван | `ivan@demo.local` | Employee | Олена |
