# 360° Assessment

Застосунок для оцінювання співробітників за методом 360°: Admin запускає Cycle, співробітники заповнюють анкети одне на одного, після закриття Cycle кожен бачить свій Report.

> **Статус:** Backend і Frontend (Angular, [Feature #25](https://github.com/klimach/360-assessment-miniproject/issues/25)) готові: увесь сценарій від запуску Cycle до Report проходить у браузері.

- Застосунок в AWS: http://63.179.79.253 · [Swagger](http://63.179.79.253/swagger) · [Health](http://63.179.79.253/health)
- Задачі: [GitHub Project](https://github.com/users/klimach/projects/2) · [Issues](https://github.com/klimach/360-assessment-miniproject/issues)

## Стек

ASP.NET Core 10 · EF Core · PostgreSQL 16 · JWT · xUnit + Testcontainers · Angular 22 + Angular Material · nginx · Docker · GitHub Actions · AWS (ECR, EC2, RDS)

```
backend/
  src/Assessment.Domain          сутності та enum
  src/Assessment.Application     сервіси, DTO, інтерфейси репозиторіїв, по папці на фічу
  src/Assessment.Infrastructure  EF Core, міграції, репозиторії, seed, JWT
  src/Assessment.Api             контролери, auth, обробка помилок, Swagger
  tests/Assessment.UnitTests
  tests/Assessment.IntegrationTests
frontend/                        Angular SPA (src/app/features/*); nginx віддає статику і проксіює /api на Backend
deploy/                          compose-файли для EC2 і ssm-run.sh для Deploy workflow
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
- **Deploy** — кожен push у `dev`: Docker images Backend і Frontend → ECR → EC2 через SSM Run Command (без SSH), далі перевірка `/health` і головної сторінки.

## AWS (`eu-central-1`)

| Ресурс | Назва | Призначення |
|---|---|---|
| ECR | `assessment-backend` | Docker images Backend |
| ECR | `assessment-frontend` | Docker images Frontend (nginx) |
| EC2 | `smp360-frontend` | `t3.micro`, nginx: статика і проксі `/api`, `/swagger`, `/health` на Backend; Elastic IP, відкритий лише порт 80 |
| EC2 | `smp360-backend` | `t3.micro`, Backend API; вхідний 8080 лише з SG Frontend, публічних вхідних портів немає |
| RDS | `smp360-db` | PostgreSQL 16, без публічного доступу |
| IAM user | `smp360-gh-deployer` | Ключі для GitHub Actions |

```
браузер → Elastic IP (smp360-frontend, nginx :80)
            ├─ /                      → статика Angular
            └─ /api, /swagger, /health → smp360-backend :8080 (приватна IP) → RDS
```

SSH на інстансах закритий; доступ для обслуговування — `aws ssm start-session --target <instance-id>`.

GitHub Secrets: `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY`. На `smp360-backend` — `/opt/assessment/.env` за зразком `deploy/backend/.env.example`; на `smp360-frontend` `.env` записує Deploy workflow.
