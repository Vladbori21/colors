# PKG — Программирование компьютерной графики

Лабораторные работы по курсу «Программирование компьютерной графики».

| № | Тема | Папка | Технологии |
|---|------|-------|-----------|
| 1 | Цветовые модели RGB ↔ HSV ↔ LAB | [lab1-colors](lab1-colors) | HTML / CSS / JavaScript |
| 4 | Базовые растровые алгоритмы (пошаговый, ЦДА, Брезенхем, Ву, Кастл-Питвей, окружность Брезенхема) | [lab4-raster](lab4-raster) | C#, .NET 8, WinForms |
| 5 | Отсечение отрезков (Коэн–Сазерленд, Цирус–Бек) | [lab5-clipping](lab5-clipping) | C#, .NET 8, WinForms |
| 6 | 3D-модель детали: аффинные преобразования, проекции, Z-буфер | [lab6-3d](lab6-3d) | C#, .NET 8, WinForms |

Лабораторная 1 доступна онлайн: https://vladbori21.github.io/colors/lab1-colors/

## Запуск лабораторных 4–6

Нужен .NET 8 SDK (Windows):

```
dotnet run --project lab4-raster/Lab4Raster
dotnet run --project lab5-clipping
dotnet run --project lab6-3d
```
