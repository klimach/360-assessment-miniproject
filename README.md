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

## Розгортання в AWS

Кожен push у `dev` запускає `.github/workflows/deploy.yml`: збирає Docker image Backend з тегом SHA коміту, пушить в ECR, по SSH оновлює контейнер на EC2 і перевіряє `GET /health` протягом ~1 хв.

- Застосунок: http://63.179.79.253
- Swagger UI: http://63.179.79.253/swagger
- Health check: http://63.179.79.253/health

### Інфраструктура (`eu-central-1`)

| Ресурс | Назва | Опис |
|---|---|---|
| ECR | `assessment-backend` | Docker images Backend, зберігаються останні 10 |
| EC2 | `smp360-backend` | `t3.micro`, Amazon Linux 2023, Docker + Compose, Elastic IP |
| RDS | `smp360-db` | PostgreSQL 16, `db.t4g.micro`, без публічного доступу |
| Security group | `smp360-ec2` | Вхідні 22 і 80 |
| Security group | `smp360-rds` | Вхідний 5432 лише з `smp360-ec2` |
| IAM role | `smp360-ec2` | Instance profile EC2, читання з ECR |
| IAM user | `smp360-gh-deployer` | Ключі для GitHub Actions, лише push в `assessment-backend` |

Міграції БД застосовуються автоматично під час старту Backend.

### Секрети

GitHub Secrets: `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY` (користувач `smp360-gh-deployer`), `EC2_HOST`, `EC2_SSH_KEY`.

На EC2 у `/opt/assessment/.env` (формат — `deploy/.env.example`): рядок підключення до RDS, `Jwt__Key`, паролі демо-користувачів. Файл не зберігається в репозиторії.

### Як повторити розгортання

1. Створити ресурси з таблиці вище. EC2 — з instance profile `smp360-ec2` і user data, що встановлює Docker, Docker Compose plugin і створює `/opt/assessment`.
2. Заповнити `/opt/assessment/.env` на EC2 за зразком `deploy/.env.example`.
3. Додати GitHub Secrets.
4. Запустити workflow **Deploy** вручну (`workflow_dispatch`) або зробити push у `dev`.
