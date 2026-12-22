# Narrative dependencies

| Variable | Writes | Reads | Endings |
| --- | --- | --- | --- |
| belief:analysis | reflection.belief/analysis | return.question/observed | separation |
| belief:anger | reflection.belief/anger |  | sabotage |
| belief:blame | reflection.belief/blame |  |  |
| belief:denial | reflection.belief/denial |  | withdrawn |
| belief:irony | reflection.belief/irony |  |  |
| belief:pleasing | reflection.belief/appease |  | caretaker |
| belief:silence | reflection.belief/quiet |  |  |
| completed:home.kitchen |  | home.return |  |
| completed:visit.arrival |  | home.after_visit |  |
| fact:friend/visit.asked_for_time | visit.message_apology/need_time, visit.unsteady/need_time |  |  |
| fact:friend/yard.heard_voice | friend.chat/tell, visit.tell_at_window/tell | visit.arrival/message_apology, visit.window/follow_at_window |  |
| fact:hero/ending.avoided_promise |  |  | sabotage |
| fact:hero/ending.kept_my_plan |  |  | separation |
| fact:hero/ending.left_home |  |  | withdrawn |
| fact:hero/ending.stayed_home |  |  | good_son |
| fact:hero/ending.took_care |  |  | caretaker |
| fact:hero/friend.acknowledged_harm | confrontation.answer/done |  |  |
| fact:hero/friend.conversation_over | friend.chat/skip, friend.deflect/done | home.reflection |  |
| fact:hero/friend.wrote | friend.deflect/done | home.followup |  |
| fact:hero/home.apologised | kitchen.pause/yield | home.after_visit/home_quiet, visit.arrival/message_apology, visit.arrival/unsteady |  |
| fact:hero/home.asked_for_space | kitchen.pause/take_time |  |  |
| fact:hero/home.boundary_kept | return.question/boundary |  |  |
| fact:hero/home.deflected_mother | kitchen.ask/joke | visit.arrival/joke |  |
| fact:hero/home.promised_message | kitchen.ask/tell | visit.arrival/checkin |  |
| fact:hero/home.reflected | reflection.belief/analysis, reflection.belief/anger, reflection.belief/appease, reflection.belief/blame, reflection.belief/denial, reflection.belief/irony, reflection.belief/leave, reflection.belief/quiet | home.confrontation, home.return |  |
| fact:hero/home.return_remembers_reply | friend.deflect/done/schedule:home.followup/schedule:home.return |  |  |
| fact:hero/skill.boundaries_read | reading.note/keep | home.grounding, home.practice |  |
| fact:hero/skill.boundaries_rehearsed | practice.calm/finish, practice.repeat/finish |  |  |
| fact:hero/skill.grounding_read | grounding.read/keep | confrontation.chat/ground, confrontation.escape/practice |  |
| fact:hero/visit.checked_the_sound | visit.listen/finish | home.after_visit/home_window |  |
| fact:hero/visit.console_invited | visit.choose_activity/play | visit.console |  |
| fact:hero/visit.window_invited | visit.choose_activity/go_window | visit.window |  |
| fact:hero/yard.heard_voice | yard.notice/listen | friend.chat/tell, return.question/observed, thought.analysis/heard, visit.choose_activity/go_window |  |
| fact:hero/yard.visited | yard.notice/keep_walking, yard.voice/done | home.friend |  |
| fact:mother/visit.checked_in | visit.checkin/send | home.after_visit/home_call |  |
| fact:mother/yard.heard_voice | visit.home_window/explain |  |  |
| meter:assertiveness | practice.calm/finish, practice.repeat/finish | confrontation.chat/boundary, return.question/boundary |  |
| meter:awareness | kitchen.pause/take_time, practice.calm/finish, practice.repeat/finish, profile:achiever, profile:dreamer, profile:rebel, profile:social, reading.note/keep, reflection.belief/analysis, return.fumble/leave | confrontation.chat/boundary, kitchen.ask/boundary, return.question/boundary |  |
| meter:deflection | confrontation.chat/irony |  |  |
| meter:grounding | grounding.read/keep |  |  |
| meter:helplessness | confrontation.chat/silence, reflection.belief/denial, reflection.belief/quiet |  |  |
| meter:self_blame | confrontation.escape/close, kitchen.pause/yield, profile:achiever, profile:quiet, reflection.belief/appease, reflection.belief/blame, return.fumble/yield |  | good_son |
| meter:tension | confrontation.chat/boundary/fumble, confrontation.chat/ground, confrontation.escape/practice, kitchen.ask/boundary/fumble, practice.calm/finish, practice.repeat/finish, profile:achiever, profile:dreamer, profile:quiet, profile:rebel, profile:social, reflection.belief/anger, return.question/boundary/fumble, visit.game/stay | confrontation.chat, confrontation.chat/boundary, return.fumble, return.question/boundary | achievement |
| profile:achiever |  | reflection.belief/appease | achievement |
| profile:dreamer |  | reflection.belief/denial |  |
| profile:quiet |  | reflection.belief/quiet |  |
| profile:rebel |  | reflection.belief/anger |  |
| profile:social |  | confrontation.chat/irony, kitchen.ask/joke, reflection.belief/irony |  |

Unreachable nodes: none
Unused lines: none
