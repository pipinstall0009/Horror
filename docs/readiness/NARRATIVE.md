# Нарратив

[К реестру](README.md) · [Подробный реестр механик](КРИТЕРИЙ_ГОТОВНОСТИ.md)

| Система | Статус | Реализация и ограничения |
| --- | --- | --- |
| Диалоги и срыв | PARTIAL | [NarrativeSession](../../Horror.Logic/Narrative/NarrativeSession.cs) разрешает выбор, срыв и фактическую реплику. Старые голоса ещё влияют на подачу |
| Память и последствия | PARTIAL | Факты, знания, очередь и журнал хранятся в сессии. Дом и друг используют [контент](../../src/game/narrative/content/). Новые главы требуют связей и проверки |
| Переписка | PARTIAL | [NarrativePanel](../../src/ui/NarrativePanel.cs) показывает доступные сюжетные сообщения. Свободная переписка не реализована |
| Самоописание | PARTIAL | 12 профилей доступны в меню и сохраняются. Часть старых условий контента ещё зависит от профиля |
| Учёт действий и портрет | DESIGN | [Проект](../design/character-development/README.md) и задачи [CD-001](../production/backlog/CD-001_BEHAVIOR.md), [CD-002](../production/backlog/CD-002_PORTRAIT.md) описывают будущую реализацию |
| Переход от голосов | DESIGN | [CD-003](../production/backlog/CD-003_INNER_SPEECH.md) определяет границы перехода |

Проверки логики находятся в [NarrativeProgressionTest](../../test/narrative/NarrativeProgressionTest.cs) и [NarrativeScalabilityTest](../../test/narrative/NarrativeScalabilityTest.cs). Исторические игровые прогоны описаны в [главе «Один вечер»](../production/milestones/01_HOME_AND_FRIEND/README.md).
