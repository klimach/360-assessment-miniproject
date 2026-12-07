# 360° Assessment

Застосунок для оцінювання співробітників за методом 360°: Admin запускає Cycle, співробітники заповнюють анкети одне на одного, після закриття Cycle кожен бачить свій Report.

> **Статус:** Backend і Frontend (Angular, [Feature #25](https://github.com/klimach/360-assessment-miniproject/issues/25)) готові: увесь сценарій від запуску Cycle до Report проходить у браузері.

- Застосунок в AWS: http://63.179.79.253 · [Swagger](http://63.179.79.253/swagger) · [Health](http://63.179.79.253/health)
- Задачі: [GitHub Project](https://github.com/users/klimach/projects/2) · [Issues](https://github.com/klimach/360-assessment-miniproject/issues)

## Стек

ASP.NET Core 10 · EF Core · PostgreSQL 16 · JWT · xUnit + Testcontainers · Angular 22 + Angular Material · nginx · Docker · GitHub Actions · AWS (ECR, EC2, RDS)

```
backend/
  src/Assessment.Domain        сутності та enum
  src/Assessment.Api           контролери, сервіси, EF Core, міграції
  tests/Assessment.UnitTests
  tests/Assessment.IntegrationTests
frontend/                      Angular SPA; nginx віддає статику і проксіює /api на Backend
deploy/                        docker-compose і .env для EC2
```

## Локальний запуск

Потрібен Docker.

```bash
cp .env.example .env    # замінити placeholder-значення
docker compose up --build
```

- Frontend: http://localhost:3000
- API: http://localhost:8080
- Swagger: http://localhost:8080/swagger

Frontend у режимі розробки (потрібен Node 24, Backend запущений у Docker):

```bash
cd frontend
npm ci
npm start               # http://localhost:4200, /api проксіюється на :8080
npm test -- --watch=false
```

Міграції та демо-дані застосовуються автоматично під час старту.

## Демо-користувачі

Паролі задаються в `.env`: `Seed__AdminPassword` для Admin, `Seed__EmployeePassword` для решти.

| Ім'я | Email | Роль | Керівник |
|---|---|---|---|
| Світлана | `svitlana@demo.local` | Admin | — |
| Олена | `olena@demo.local` | Employee | — |
| Андрій | `andrii@demo.local` | Employee | Олена |
| Марія | `maria@demo.local` | Employee | Олена |
| Іван | `ivan@demo.local` | Employee | Олена |

`POST /api/auth/login` з `{ "email", "password" }` повертає JWT (8 год). У Swagger — кнопка **Authorize**.

## Тести

Потрібні .NET 10 SDK і запущений Docker (інтеграційні тести піднімають PostgreSQL через Testcontainers).

```bash
cd backend
dotnet test Assessment.slnx
```

## CI/CD

- **CI** — build і тести Backend і Frontend на кожен PR у `dev`, `main`, `feature/**`.
- **PR Validation** — формат назви `Type #N: опис`, `Closes #N`, лейбли.
- **Deploy** — кожен push у `dev`: Docker images Backend і Frontend → ECR → EC2, далі перевірка `/health` і головної сторінки.

## AWS (`eu-central-1`)

| Ресурс | Назва | Призначення |
|---|---|---|
| ECR | `assessment-backend` | Docker images Backend |
| ECR | `assessment-frontend` | Docker images Frontend (nginx) |
| EC2 | `smp360-backend` | `t3.micro`, Docker Compose (nginx на порту 80 → Backend), Elastic IP |
| RDS | `smp360-db` | PostgreSQL 16, без публічного доступу |
| IAM user | `smp360-gh-deployer` | Ключі для GitHub Actions |

GitHub Secrets: `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY`, `EC2_HOST`, `EC2_SSH_KEY`. На EC2 — `/opt/assessment/.env` за зразком `deploy/.env.example`.
