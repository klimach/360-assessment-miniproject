import { TranslationKey } from './en';

export const uk: Record<TranslationKey, string> = {
  'app.name': '360° Assessment',
  'app.tagline': 'Зворотний зв’язок з усіх боків',

  'common.cancel': 'Скасувати',
  'common.save': 'Зберегти',
  'common.create': 'Створити',
  'common.back': 'Назад',
  'common.retry': 'Спробувати ще',
  'common.loading': 'Завантаження…',
  'common.close': 'Закрити',

  'lang.switch': 'Language: English',
  'theme.title': 'Тема',
  'theme.system': 'Системна',
  'theme.light': 'Світла',
  'theme.dark': 'Темна',

  'role.Admin': 'Admin',
  'role.Employee': 'Employee',

  'nav.main': 'Робочий простір',
  'nav.admin': 'Адміністрування',
  'nav.home': 'Головна',
  'nav.menu': 'Меню',

  'nav.assignments': 'My Assignments',
  'nav.assignmentsDesc': 'Анкети, які потрібно заповнити',

  'relation.Self': 'Self',
  'relation.Manager': 'Manager',
  'relation.Peer': 'Peer',
  'relation.Subordinate': 'Subordinate',
  'relation.you.Self': 'Самооцінка',
  'relation.you.Manager': 'Ви — Manager',
  'relation.you.Peer': 'Ви — Peer',
  'relation.you.Subordinate': 'Ви — Subordinate',

  'assignments.cycle': 'Cycle: {name}',
  'assignments.progress': 'анкет надіслано',
  'assignments.reviewee': 'Кого оцінити',
  'assignments.role': 'Ваша роль',
  'assignments.status': 'Статус',
  'assignments.submitted': 'Надіслано',
  'assignments.pending': 'Не надіслано',
  'assignments.fill': 'Заповнити',
  'assignments.view': 'Переглянути',
  'assignments.emptyTitle': 'Немає анкет для заповнення',
  'assignments.emptyText':
    'Зараз немає Active Cycle. Анкети з’являться тут, коли Admin запустить Cycle.',

  'questionnaire.about': 'Оцінювання',
  'questionnaire.openQuestions': 'Відкриті питання',
  'questionnaire.scaleLow': '1 — зовсім ні',
  'questionnaire.scaleHigh': '5 — повністю',
  'questionnaire.textPlaceholder': 'Ваша відповідь',
  'questionnaire.selfHint':
    'Це ваша самооцінка. Відповідайте чесно — її порівняють з тим, як вас бачать інші.',
  'questionnaire.readOnly': 'Анкету надіслано. Змінити відповіді вже не можна.',
  'questionnaire.remaining': 'Залишилось питань: {count}',
  'questionnaire.ready': 'Відповіді на всі питання є',
  'questionnaire.submit': 'Надіслати',
  'questionnaire.confirmTitle': 'Надіслати анкету?',
  'questionnaire.confirmText': 'Після надсилання змінити відповіді не можна.',
  'questionnaire.sent': 'Анкету надіслано. Дякуємо!',

  'user.logout': 'Вийти',

  'login.title': 'Вхід',
  'login.subtitle': 'Увійдіть за робочим email',
  'login.email': 'Email',
  'login.password': 'Пароль',
  'login.showPassword': 'Показати пароль',
  'login.hidePassword': 'Сховати пароль',
  'login.submit': 'Увійти',
  'login.invalid': 'Невірний email або пароль.',
  'login.tooMany': 'Забагато спроб. Спробуйте за хвилину.',
  'login.demo': 'Демо-користувачі',
  'login.emailRequired': 'Введіть email',
  'login.emailInvalid': 'Некоректний email',
  'login.passwordRequired': 'Введіть пароль',

  'session.expired': 'Сесія завершилась. Увійдіть знову.',
  'access.denied': 'Ця сторінка доступна лише Admin.',

  'home.greeting': 'Вітаємо, {name}',
  'home.subtitle': 'Ось що можна зробити сьогодні.',

  'error.network': 'Сервер недоступний. Перевірте з’єднання і спробуйте ще.',
  'error.generic': 'Щось пішло не так. Спробуйте ще раз.',
  'error.400': 'Деякі поля заповнені некоректно.',
  'error.403': 'Немає доступу до цієї дії.',
  'error.404': 'Не знайдено.',
  'error.409': 'Дія конфліктує з поточним станом.',
};
