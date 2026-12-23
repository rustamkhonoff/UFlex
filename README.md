# UFlex

Flexbox для uGUI и TextMeshPro на движке [Yoga](https://github.com/facebook/yoga). Настройки называются и работают так же, как в Yoga, а результат записывается в обычные `RectTransform`. Раскладка пересчитывается в Play Mode и в Edit Mode.

**Нужно:** Unity 6.0 или новее, пакет `com.unity.ugui` 2.0 (TextMeshPro входит в него).

- [Установка](#установка)
- [Быстрый старт](#быстрый-старт)
- [Как это устроено](#как-это-устроено)
- [Настройки](#настройки)
- [Рецепты](#рецепты)
- [Текст и другое содержимое](#текст-и-другое-содержимое)
- [Работа из кода](#работа-из-кода)
- [Edit Mode](#edit-mode)
- [Производительность](#производительность)
- [Платформы](#платформы)
- [Ограничения](#ограничения)
- [Если что-то не так](#если-что-то-не-так)

## Установка

**Window → Package Manager → + → Install package from git URL** и вставьте:

```
https://github.com/rustamkhonoff/UFlex.git
```

Или добавьте строку в `Packages/manifest.json`:

```json
"com.rustamkhonoff.uflex": "https://github.com/rustamkhonoff/UFlex.git"
```

Если в проекте ещё не было TextMeshPro, импортируйте шрифты: **Window → TextMeshPro → Import TMP Essential Resources**.

## Быстрый старт

Самый быстрый путь: **GameObject → UFlex → Example Card**. Появится карточка с иконкой и двумя текстами. Измените текст `Body` в инспекторе: карточка вырастет вместе с ним, Play нажимать не нужно.

С нуля:

1. **GameObject → UFlex → Flex Root**. Это корень раскладки. Размер он берёт из своего `RectTransform`.
2. Внутри корня создайте **UFlex → Flex Element** или **Flex Text (TMP)**. На готовый объект просто добавьте компонент `Flex Element`.
3. У корня задайте `Flex Direction`, `Column Gap`, `Row Gap` и `Padding`, у элементов `Width`, `Height` или `Flex Grow`.

## Как это устроено

| Компонент | Что делает |
| --- | --- |
| `FlexRoot` | Корень. Считает всё дерево под собой, не чаще одного раза за кадр |
| `FlexElement` | Один узел. Одновременно элемент своего родителя и контейнер для своих детей |

- Порядок элементов совпадает с порядком объектов в иерархии. Поменять его без перестановки можно через `Order`.
- Дочерний объект без `FlexElement` в раскладке не участвует и живёт на своих якорях. Так удобно делать фон, рамку или бейдж.
- Все уровни от корня до элемента должны иметь `FlexElement`. Объект без него обрывает цепочку, и элементы под ним не считаются.
- `SetActive(false)` убирает элемент из раскладки, соседи занимают его место.
- Корень внутри другого корня считается отдельно и не является элементом внешнего дерева.

### Чем управляет раскладка

| Поле `RectTransform` | Кто управляет |
| --- | --- |
| Якоря, позиция, `sizeDelta` элемента | UFlex, в инспекторе эти поля заблокированы |
| `pivot`, `rotation`, `scale` | Вы. Анимация поворота и масштаба пересчёт не вызывает |
| `RectTransform` корня | Вы, кроме осей с включённым `Fit Width` или `Fit Height` |

### Поля `FlexRoot`

| Поле | Значение |
| --- | --- |
| `Fit Width` | Ширина корня берётся из содержимого |
| `Fit Height` | Высота корня берётся из содержимого. Нужна для `content` в `ScrollRect` |
| `Classic Errata` | Поведение старых версий Yoga вместо правил CSS. Обычно выключено |

## Настройки

По умолчанию действуют правила Yoga, а не CSS: направление `Column`, `Flex Shrink` равен 0.

### Container: как контейнер раскладывает детей

| Поле | Значения | По умолчанию |
| --- | --- | --- |
| `Flex Direction` | `Column`, `ColumnReverse`, `Row`, `RowReverse` | `Column` |
| `Flex Wrap` | `NoWrap`, `Wrap`, `WrapReverse` | `NoWrap` |
| `Justify Content` | Выравнивание вдоль направления: `FlexStart`, `Center`, `FlexEnd`, `SpaceBetween`, `SpaceAround`, `SpaceEvenly` | `Auto`, то есть от начала |
| `Align Items` | Выравнивание поперёк: `Stretch`, `FlexStart`, `Center`, `FlexEnd`, `Baseline` | `Stretch` |
| `Align Content` | Распределение строк, когда включён `Wrap` | `Auto` |
| `Column Gap`, `Row Gap` | Промежуток между колонками и между строками | нет |
| `Padding` | Внутренние отступы | нет |

### Item: как элемент ведёт себя у родителя

| Поле | Что делает | По умолчанию |
| --- | --- | --- |
| `Flex Grow` | Доля свободного места, которую элемент забирает | 0 |
| `Flex Shrink` | Насколько элемент сжимается, если места не хватает | 0 |
| `Flex Basis` | Исходный размер вдоль направления до роста и сжатия | `Auto` |
| `Align Self` | Своё выравнивание вместо `Align Items` родителя | `Auto` |
| `Order` | Порядок в раскладке, меньшие значения идут раньше | 0 |
| `Margin` | Внешние отступы. `Auto` забирает всё свободное место | нет |
| `Position Type` | `Relative` или `Absolute`. `Absolute` вынимает элемент из потока | `Relative` |
| `Inset` | Смещения `left`, `top`, `right`, `bottom`. В Yoga это `position` | нет |

### Size: размер

`Width`, `Height`, `Min Width`, `Min Height`, `Max Width`, `Max Height` и `Aspect Ratio` (ширина, делённая на высоту, 0 выключает).

| Единица | Смысл | Из кода |
| --- | --- | --- |
| `Points` | Единицы Canvas | `120` или `Length.Point(120)` |
| `%` | Процент от размера родителя | `Length.Percent(50)` |
| `Auto` | По содержимому или по правилам flex | `Length.Auto` |
| `Max Content` | По содержимому без переноса | `Length.MaxContent` |
| `Fit Content` | По содержимому, но не шире доступного | `Length.FitContent` |
| `Stretch` | Всё доступное место | `Length.Stretch` |
| `None` | Не задано | `Length.Undefined` |

### Other

| Поле | Что делает |
| --- | --- |
| `Display` | `Flex`, `None` (места не занимает) или `Contents` (дети раскладываются так, будто этого узла нет) |
| `Direction` | Письмо слева направо или справа налево |
| `Overflow` | Влияет только на расчёт. Чтобы обрезать картинку, добавьте `RectMask2D` |
| `Box Sizing` | Входят ли `Padding` и `Border` в заданный размер |
| `Border` | Толщина рамки для расчёта. Сама рамка не рисуется |

Подробное описание каждого свойства с примерами есть в [документации Yoga](https://www.yogalayout.dev/docs/styling/).

## Рецепты

**Строка: иконка, текст на всё оставшееся место, кнопка**

- Контейнер: `Flex Direction = Row`, `Align Items = Center`, `Column Gap = 12`.
- Иконка и кнопка: заданы `Width` и `Height`.
- Текст: `Flex Grow = 1`, `Flex Shrink = 1`. Без `Flex Shrink` длинный текст не перенесётся, а вытолкнет кнопку за край.

**Текст в колонке рядом с иконкой**

`Flex Grow = 1` и `Flex Shrink = 1` ставятся на колонку, то есть на прямого ребёнка строки. Сами тексты внутри колонки растягиваются по ширине.

**Сетка**

- Контейнер: `Flex Direction = Row`, `Flex Wrap = Wrap`, `Align Content = FlexStart`, `Column Gap = 8`, `Row Gap = 8`.
- Ячейка: заданы `Width` и `Height`. Проценты не учитывают промежутки: четыре ячейки по `25%` с `Column Gap` в одну строку не поместятся.

**Прижать элемент к правому краю строки**

Дайте ему `Margin left = Auto`.

**Элемент по центру**

Контейнер: `Justify Content = Center`, `Align Items = Center`.

**Бейдж в углу карточки**

`Position Type = Absolute`, `Inset top = 8`, `Inset right = 8`.

**Прокручиваемый список**

1. На `content` внутри `ScrollRect` добавьте `FlexRoot`.
2. Якоря `content` растяните по ширине и прижмите к верху: min `(0, 1)`, max `(1, 1)`, `pivot.y = 1`.
3. Включите `Fit Height`. `ContentSizeFitter` и `VerticalLayoutGroup` на этом объекте не нужны.

Для горизонтального списка то же самое с `Fit Width` и `Flex Direction = Row`.

**Анимация сдвига**

Позицию самого элемента раскладка вернёт на место. Положите видимую часть в дочерний объект без `FlexElement` и двигайте его.

## Текст и другое содержимое

Элемент без детей с `FlexElement` измеряет своё содержимое сам:

| Содержимое | Размер | Когда пересчитывается |
| --- | --- | --- |
| `TextMeshProUGUI` | По тексту, с переносом под доступную ширину | При смене текста, шрифта, размера. После смены `margin` из кода вызовите `MarkContentDirty()` |
| `Image` | Размер спрайта | При смене спрайта |
| Обычный `LayoutGroup`, `LayoutElement` | Их предпочтительный размер | После `MarkContentDirty()` |
| Свой компонент | То, что вернёт `IFlexMeasure` | После `MarkContentDirty()` |

- Заданные `Width` и `Height` важнее размера содержимого.
- Auto Size у TMP включайте только при заданных ширине и высоте. Иначе текст подстраивается под рамку, а рамка под текст.
- `RawImage` своего размера не сообщает, задайте ему `Width` и `Height`.
- `Flex Shrink` не сжимает текст в колонке ниже его высоты, как в CSS. Чтобы сжимал, задайте `Min Height = 0`.
- Обрезку с многоточием даёт `Max Height` вместе с `Overflow = Ellipsis` в TMP.
- Если на объекте с текстом лежат дети с `FlexElement`, он становится контейнером и текст не измеряет. Держите текст отдельным элементом.

Свой источник размера:

```csharp
using UFlex;
using UnityEngine;

[RequireComponent(typeof(FlexElement))]
public sealed class Bars : MonoBehaviour, IFlexMeasure
{
    [SerializeField] private int count = 5;

    public int Count
    {
        get => count;
        set
        {
            count = value;
            GetComponent<FlexElement>().MarkContentDirty();
        }
    }

    public Vector2 Measure(float maxWidth, float maxHeight) => new Vector2(count * 12, 40);
}
```

`maxWidth` и `maxHeight` равны `float.PositiveInfinity`, если ограничения нет.

## Работа из кода

Все свойства меняются прямо на компоненте. Сколько бы их ни поменялось за кадр, расчёт будет один, перед отрисовкой этого же кадра.

```csharp
using TMPro;
using UFlex;
using UnityEngine;

public sealed class CardExample : MonoBehaviour
{
    [SerializeField] private FlexElement card;
    [SerializeField] private TMP_Text title;

    private void Start()
    {
        card.FlexDirection = FlexDirection.Row;
        card.AlignItems = Align.Center;
        card.Width = Length.Percent(100);
        card.Height = Length.Auto;
        card.ColumnGap = 12;
        card.Padding = new Edges(16, 8);
        card.Margin = new Edges { bottom = 10 };

        title.text = "Текст можно менять как обычно";
    }
}
```

Создание элемента:

```csharp
var item = new GameObject("Item", typeof(RectTransform), typeof(FlexElement));
item.transform.SetParent(root.transform, false);
var element = item.GetComponent<FlexElement>();
element.Height = 48;
```

Готовый стиль целиком:

```csharp
FlexStyle style = FlexStyle.Default;
style.flexGrow = 1;
style.minWidth = 120;
element.Style = style;
```

| Вызов | Когда нужен |
| --- | --- |
| `root.LayoutNow()` | Размеры нужны сразу, в этой же строке кода |
| `element.MarkContentDirty()` | Изменился размер, который возвращает `IFlexMeasure`, `LayoutGroup` или `LayoutElement`, либо `margin` у TMP |
| `element.RefreshContent()` | В Play Mode на уже разложенный объект добавили или с него сняли текст, картинку или `IFlexMeasure` |

`LayoutNow()` в цикле по элементам отменяет выигрыш от одного расчёта за кадр. Сначала внесите все изменения, потом вызовите его один раз.

## Edit Mode

Пересчёт идёт сам, Play Mode не нужен. Он срабатывает на:

- правку текста, шрифта, размера и отступов TMP, смену спрайта у `Image`;
- правку любых полей `FlexElement` и `FlexRoot`, в том числе у нескольких выделенных объектов;
- добавление, удаление, копирование, перестановку и выключение объектов;
- добавление и удаление компонентов;
- Undo и Redo, открытие сцены, перекомпиляцию скриптов, правку и откат префабов.

Поля, которыми управляет раскладка, не помечают сцену изменённой.

## Производительность

Время одного обновления в микросекундах, слева uGUI, справа UFlex. Mac, Unity 6000.3.16f1, Mono, release.

| Раскладка | Изменился один | Изменились все | Смена ширины | Создание |
| --- | --- | --- | --- | --- |
| `VerticalLayoutGroup`, 100 | 561 / **29** | 697 / **73** | 601 / **50** | 1 193 / **564** |
| `VerticalLayoutGroup`, 1000 | 6 830 / **251** | 8 238 / **739** | 7 235 / **505** | 10 704 / **4 474** |
| `HorizontalLayoutGroup`, 100 | 565 / **30** | 701 / **74** | 561 / **22** | 1 017 / **430** |
| `GridLayoutGroup`, 100 | 121 / **47** | 138 / **71** | 121 / **23** | **401** / 428 |
| `GridLayoutGroup`, 1000 | 1 206 / **517** | 1 388 / **722** | 1 201 / **225** | **2 529** / 4 594 |
| Вложенные строки, 100 | 4 594 / **66** | 4 950 / **553** | 4 888 / **366** | 8 382 / **3 237** |
| Вложенные строки с TMP, 100 | 4 917 / **107** | 7 589 / **2 777** | 10 649 / **3 810** | 27 638 / **21 421** |

WebGL, Chrome, release:

| Раскладка | Изменился один | Изменились все | Смена ширины | Создание |
| --- | --- | --- | --- | --- |
| `VerticalLayoutGroup`, 1000 | 6 765 / **755** | 8 045 / **1 190** | 7 060 / **950** | 9 795 / **4 265** |
| `GridLayoutGroup`, 1000 | 1 330 / **1 070** | 1 450 / **1 145** | 1 325 / **695** | **2 320** / 4 035 |
| Вложенные строки с TMP, 100 | 4 475 / **185** | 6 090 / **2 540** | 8 030 / **2 865** | 22 280 / **14 940** |

Большую сетку `GridLayoutGroup` создаёт быстрее. Телефоны и Mac IL2CPP не измерялись.

- Кадр без изменений не стоит ничего.
- Независимые части интерфейса держите под разными `FlexRoot`: изменение в одной не пересчитывает другую.
- Длинные списки по-прежнему стоит виртуализировать: раскладка этого не заменяет.
- Не делайте больше 20 вложенных уровней, где все размеры зависят от содержимого. Время Yoga на них растёт экспоненциально. Заданный размер на промежуточном уровне это снимает.

## Платформы

Yoga и мост к ней лежат одним файлом `Plugins/Source/uflex.cpp`. Для IL2CPP, включая WebGL, его компилирует сама Unity вместе со сборкой, поэтому отдельные библиотеки под версии Unity не нужны.

| Где | Как подключается | Проверка |
| --- | --- | --- |
| Редактор и Mono на macOS | `Plugins/macOS/uflex_native.dylib` | Проверено в 6000.3.16f1 |
| WebGL | Исходник | Проверено в 6000.3.16f1, Chrome |
| Редактор и Mono на Windows x64 | `Plugins/Windows/uflex_native.dll` | Собрано, в Unity не запускалось |
| Android, iOS и другие с IL2CPP | Исходник | Не проверялось |
| Редактор на Linux | Библиотеки нет | Не поддерживается |

Имена функций Yoga в файле изменены, поэтому они не конфликтуют с копией Yoga внутри самой Unity.

Обновление Yoga: `python3 Native~/amalgamate.py <папка yoga> Plugins/Source/uflex.cpp`, затем `Native~/build_macos.sh` на Mac. `uflex_native.dll` собирается отдельно любым компилятором C++17 из того же файла. Сейчас используется коммит `314274d` ветки main.

## Ограничения

- CSS Grid пока нет, сетка делается через `Flex Wrap`.
- `FlexRoot` внутри обычного `LayoutGroup` не сообщает ему свой размер.
- `ContentSizeFitter` и `AspectRatioFitter` на объекте с `FlexElement` спорят с раскладкой за размер. Вместо них есть `Width`, `Height`, `Aspect Ratio`, `Fit Width` и `Fit Height`.
- `Display = None` освобождает место, но объект остаётся активным, и TMP может рисовать текст за пределами нулевой рамки. Чтобы скрыть объект, используйте `SetActive(false)`.
- На экранном Canvas размеры округляются до целых пикселей экрана. В World Space округления нет.

## Если что-то не так

| Что видно | Причина |
| --- | --- |
| Элемент не двигается | Нет `FlexRoot` наверху или один из родителей без `FlexElement` |
| Элемент нулевого размера | Содержимого нет, а `Width`, `Height` или `Flex Grow` не заданы |
| Текст не переносится | У текста или его колонки в строке не задан `Flex Shrink = 1`, или в TMP выключен перенос |
| Элементы вылезают за край | `Flex Shrink` по умолчанию 0. Поставьте 1 или включите `Flex Wrap` |
| Поля `RectTransform` серые | Так и должно быть: ими управляет раскладка |
| `DllNotFoundException: uflex_native` | Для этой системы нет библиотеки, смотрите [Платформы](#платформы) |

## Лицензия Yoga

Yoga распространяется по лицензии MIT, текст в [Third Party Notices.md](Third%20Party%20Notices.md).
