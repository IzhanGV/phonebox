// PhoneBox interface translations for popup pages, alternative page layouts, "tap opens a page", the "rest the phone"
// rule action, the skip buttons and the Discord voice settings. See docs/DEVELOPMENT.md for the locale checks.
// Merged per language, so the earlier packs keep their entries (check-release.py parses the literal below).
function pbPagesMerge(prev, extra) {
  const next = { ...prev };
  for (const [lang, pack] of Object.entries(extra)) {
    const old = next[lang] || {};
    next[lang] = {
      ...old,
      ...(pack.strings && { strings: { ...old.strings, ...pack.strings } }),
      ...(pack.catalog && { catalog: { ...old.catalog, ...pack.catalog } }),
    };
  }
  return next;
}
window.PhoneBoxLocaleData = Object.assign(window.PhoneBoxLocaleData || {}, pbPagesMerge(window.PhoneBoxLocaleData, {
  "en": {
    "strings": {
      "s.js.popup": "Popup page",
      "s.js.popupHint": "Left out of swiping; opens over the panel when a widget or page button asks for it",
      "s.js.layoutOf": "Shown in place of",
      "s.js.layoutOfHint": "Another layout of a page: it takes that page's place while the rule is active",
      "s.js.layoutNone": "No page (a page of its own)",
      "s.js.layoutRule": "while this rule is active",
      "s.js.layoutPickRule": "Pick a rule…",
      "s.js.tapOpens": "Tapping this widget opens",
      "s.js.tapNothing": "Nothing",
      "s.r.onlyWhileLayout": "Pages set to follow this rule are shown while it is active",
      "s.r.onlyWhileRest": "Night screen while the rule is active; the screen turns off if the phone is not gaining charge",
      "w.discord.userVolume": "Their volume",
      "w.discord.userMute": "Mute for me",
      "w.discord.micVolume": "Microphone volume",
      "w.discord.outVolume": "Output volume",
      "w.discord.micDevice": "Microphone",
      "w.discord.outDevice": "Output device",
      "w.discord.noise": "Noise suppression",
      "w.discord.echo": "Echo cancellation",
      "w.discord.gain": "Automatic gain"
    }
  },
  "es": {
    "strings": {
      "s.js.popup": "Página emergente",
      "s.js.popupHint": "No aparece al deslizar; se abre encima del panel cuando la pide un widget o un botón de página",
      "s.js.layoutOf": "Se muestra en lugar de",
      "s.js.layoutOfHint": "Otro diseño de una página: ocupa su sitio mientras la regla está activa",
      "s.js.layoutNone": "Ninguna (página independiente)",
      "s.js.layoutRule": "mientras esta regla esté activa",
      "s.js.layoutPickRule": "Elige una regla…",
      "s.js.tapOpens": "Al tocar este widget se abre",
      "s.js.tapNothing": "Nada",
      "s.r.onlyWhileLayout": "Las páginas que siguen esta regla se muestran mientras esté activa",
      "s.r.onlyWhileRest": "Pantalla nocturna mientras la regla esté activa; la pantalla se apaga si el móvil no está ganando carga",
      "w.discord.userVolume": "Su volumen",
      "w.discord.userMute": "Silenciar para mí",
      "w.discord.micVolume": "Volumen del micrófono",
      "w.discord.outVolume": "Volumen de salida",
      "w.discord.micDevice": "Micrófono",
      "w.discord.outDevice": "Dispositivo de salida",
      "w.discord.noise": "Supresión de ruido",
      "w.discord.echo": "Cancelación de eco",
      "w.discord.gain": "Ganancia automática"
    },
    "catalog": {
      "change page layouts": "cambiar el diseño de páginas",
      "rest the phone": "poner el móvil en reposo",
      "Skip buttons (10 and 30 seconds)": "Botones de salto (10 y 30 segundos)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Ajustes de voz al tocar un nombre (volumen y silencio por persona; tu micrófono y tu salida)"
    }
  },
  "tr": {
    "strings": {
      "s.js.popup": "Açılır sayfa",
      "s.js.popupHint": "Kaydırmaya dahil değildir; bir widget veya sayfa düğmesi istediğinde panelin üzerinde açılır",
      "s.js.layoutOf": "Şunun yerine gösterilir",
      "s.js.layoutOfHint": "Bir sayfanın başka bir düzeni: kural etkinken o sayfanın yerini alır",
      "s.js.layoutNone": "Yok (kendi başına bir sayfa)",
      "s.js.layoutRule": "bu kural etkinken",
      "s.js.layoutPickRule": "Bir kural seçin…",
      "s.js.tapOpens": "Bu widget’a dokununca açılır",
      "s.js.tapNothing": "Hiçbir şey",
      "s.r.onlyWhileLayout": "Bu kuralı izleyen sayfalar kural etkinken gösterilir",
      "s.r.onlyWhileRest": "Kural etkinken gece ekranı; telefonun şarjı artmıyorsa ekran kapanır",
      "w.discord.userVolume": "Ses düzeyi",
      "w.discord.userMute": "Benim için sustur",
      "w.discord.micVolume": "Mikrofon sesi",
      "w.discord.outVolume": "Çıkış sesi",
      "w.discord.micDevice": "Mikrofon",
      "w.discord.outDevice": "Çıkış aygıtı",
      "w.discord.noise": "Gürültü engelleme",
      "w.discord.echo": "Yankı engelleme",
      "w.discord.gain": "Otomatik kazanç"
    },
    "catalog": {
      "change page layouts": "sayfa düzenlerini değiştir",
      "rest the phone": "telefonu dinlendir",
      "Skip buttons (10 and 30 seconds)": "Atlama düğmeleri (10 ve 30 saniye)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Bir ada dokununca ses ayarları (kişi başına ses ve susturma; kendi mikrofonunuz ve çıkışınız)"
    }
  },
  "de": {
    "strings": {
      "s.js.popup": "Popup-Seite",
      "s.js.popupHint": "Nicht Teil des Wischens; öffnet sich über dem Panel, wenn ein Widget oder eine Seitentaste sie aufruft",
      "s.js.layoutOf": "Angezeigt anstelle von",
      "s.js.layoutOfHint": "Ein anderes Layout einer Seite: Es nimmt deren Platz ein, solange die Regel aktiv ist",
      "s.js.layoutNone": "Keine Seite (eigenständige Seite)",
      "s.js.layoutRule": "solange diese Regel aktiv ist",
      "s.js.layoutPickRule": "Regel wählen…",
      "s.js.tapOpens": "Antippen dieses Widgets öffnet",
      "s.js.tapNothing": "Nichts",
      "s.r.onlyWhileLayout": "Seiten, die dieser Regel folgen, werden angezeigt, solange sie aktiv ist",
      "s.r.onlyWhileRest": "Nachtbildschirm, solange die Regel aktiv ist; der Bildschirm geht aus, wenn das Telefon nicht an Ladung gewinnt",
      "w.discord.userVolume": "Lautstärke der Person",
      "w.discord.userMute": "Für mich stummschalten",
      "w.discord.micVolume": "Mikrofonlautstärke",
      "w.discord.outVolume": "Ausgabelautstärke",
      "w.discord.micDevice": "Mikrofon",
      "w.discord.outDevice": "Ausgabegerät",
      "w.discord.noise": "Rauschunterdrückung",
      "w.discord.echo": "Echounterdrückung",
      "w.discord.gain": "Automatische Verstärkung"
    },
    "catalog": {
      "change page layouts": "Seitenlayouts wechseln",
      "rest the phone": "Telefon ruhen lassen",
      "Skip buttons (10 and 30 seconds)": "Sprungtasten (10 und 30 Sekunden)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Spracheinstellungen beim Antippen eines Namens (Lautstärke und Stummschaltung je Person; eigenes Mikrofon und Ausgabe)"
    }
  },
  "fr": {
    "strings": {
      "s.js.popup": "Page contextuelle",
      "s.js.popupHint": "Hors du balayage ; s’ouvre par-dessus le panneau à la demande d’un widget ou d’un bouton de page",
      "s.js.layoutOf": "Affichée à la place de",
      "s.js.layoutOfHint": "Une autre disposition d’une page : elle prend sa place tant que la règle est active",
      "s.js.layoutNone": "Aucune page (page indépendante)",
      "s.js.layoutRule": "tant que cette règle est active",
      "s.js.layoutPickRule": "Choisir une règle…",
      "s.js.tapOpens": "Toucher ce widget ouvre",
      "s.js.tapNothing": "Rien",
      "s.r.onlyWhileLayout": "Les pages qui suivent cette règle s’affichent tant qu’elle est active",
      "s.r.onlyWhileRest": "Écran de nuit tant que la règle est active ; l’écran s’éteint si le téléphone ne gagne pas de charge",
      "w.discord.userVolume": "Son volume",
      "w.discord.userMute": "Couper pour moi",
      "w.discord.micVolume": "Volume du micro",
      "w.discord.outVolume": "Volume de sortie",
      "w.discord.micDevice": "Micro",
      "w.discord.outDevice": "Périphérique de sortie",
      "w.discord.noise": "Suppression du bruit",
      "w.discord.echo": "Annulation de l’écho",
      "w.discord.gain": "Gain automatique"
    },
    "catalog": {
      "change page layouts": "changer la disposition des pages",
      "rest the phone": "mettre le téléphone au repos",
      "Skip buttons (10 and 30 seconds)": "Boutons de saut (10 et 30 secondes)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Réglages vocaux en touchant un nom (volume et sourdine par personne ; votre micro et votre sortie)"
    }
  },
  "it": {
    "strings": {
      "s.js.popup": "Pagina a comparsa",
      "s.js.popupHint": "Esclusa dallo scorrimento; si apre sopra il pannello quando la richiede un widget o un pulsante di pagina",
      "s.js.layoutOf": "Mostrata al posto di",
      "s.js.layoutOfHint": "Un altro layout di una pagina: ne prende il posto mentre la regola è attiva",
      "s.js.layoutNone": "Nessuna pagina (pagina a sé)",
      "s.js.layoutRule": "mentre questa regola è attiva",
      "s.js.layoutPickRule": "Scegli una regola…",
      "s.js.tapOpens": "Toccando questo widget si apre",
      "s.js.tapNothing": "Niente",
      "s.r.onlyWhileLayout": "Le pagine che seguono questa regola vengono mostrate mentre è attiva",
      "s.r.onlyWhileRest": "Schermata notturna mentre la regola è attiva; lo schermo si spegne se il telefono non sta guadagnando carica",
      "w.discord.userVolume": "Volume della persona",
      "w.discord.userMute": "Silenzia per me",
      "w.discord.micVolume": "Volume del microfono",
      "w.discord.outVolume": "Volume di uscita",
      "w.discord.micDevice": "Microfono",
      "w.discord.outDevice": "Dispositivo di uscita",
      "w.discord.noise": "Soppressione del rumore",
      "w.discord.echo": "Cancellazione dell’eco",
      "w.discord.gain": "Guadagno automatico"
    },
    "catalog": {
      "change page layouts": "cambiare il layout delle pagine",
      "rest the phone": "mettere a riposo il telefono",
      "Skip buttons (10 and 30 seconds)": "Pulsanti di salto (10 e 30 secondi)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Impostazioni vocali toccando un nome (volume e silenziamento per persona; il tuo microfono e la tua uscita)"
    }
  },
  "pt": {
    "strings": {
      "s.js.popup": "Página emergente",
      "s.js.popupHint": "Fica fora do deslizar; abre por cima do painel quando um widget ou botão de página a pede",
      "s.js.layoutOf": "Mostrada no lugar de",
      "s.js.layoutOfHint": "Outra disposição de uma página: ocupa o lugar dela enquanto a regra está ativa",
      "s.js.layoutNone": "Nenhuma página (página própria)",
      "s.js.layoutRule": "enquanto esta regra estiver ativa",
      "s.js.layoutPickRule": "Escolha uma regra…",
      "s.js.tapOpens": "Tocar neste widget abre",
      "s.js.tapNothing": "Nada",
      "s.r.onlyWhileLayout": "As páginas que seguem esta regra são mostradas enquanto ela estiver ativa",
      "s.r.onlyWhileRest": "Ecrã noturno enquanto a regra estiver ativa; o ecrã desliga-se se o telemóvel não estiver a ganhar carga",
      "w.discord.userVolume": "Volume da pessoa",
      "w.discord.userMute": "Silenciar para mim",
      "w.discord.micVolume": "Volume do microfone",
      "w.discord.outVolume": "Volume de saída",
      "w.discord.micDevice": "Microfone",
      "w.discord.outDevice": "Dispositivo de saída",
      "w.discord.noise": "Supressão de ruído",
      "w.discord.echo": "Cancelamento de eco",
      "w.discord.gain": "Ganho automático"
    },
    "catalog": {
      "change page layouts": "mudar a disposição das páginas",
      "rest the phone": "pôr o telemóvel em repouso",
      "Skip buttons (10 and 30 seconds)": "Botões de salto (10 e 30 segundos)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Definições de voz ao tocar num nome (volume e silêncio por pessoa; o seu microfone e a sua saída)"
    }
  },
  "pt-BR": {
    "strings": {
      "s.js.popup": "Página pop-up",
      "s.js.popupHint": "Fica fora do deslize; abre sobre o painel quando um widget ou botão de página pedir",
      "s.js.layoutOf": "Mostrada no lugar de",
      "s.js.layoutOfHint": "Outro layout de uma página: ocupa o lugar dela enquanto a regra está ativa",
      "s.js.layoutNone": "Nenhuma página (página própria)",
      "s.js.layoutRule": "enquanto esta regra estiver ativa",
      "s.js.layoutPickRule": "Escolha uma regra…",
      "s.js.tapOpens": "Tocar neste widget abre",
      "s.js.tapNothing": "Nada",
      "s.r.onlyWhileLayout": "As páginas que seguem esta regra aparecem enquanto ela estiver ativa",
      "s.r.onlyWhileRest": "Tela noturna enquanto a regra estiver ativa; a tela desliga se o celular não estiver ganhando carga",
      "w.discord.userVolume": "Volume da pessoa",
      "w.discord.userMute": "Silenciar para mim",
      "w.discord.micVolume": "Volume do microfone",
      "w.discord.outVolume": "Volume de saída",
      "w.discord.micDevice": "Microfone",
      "w.discord.outDevice": "Dispositivo de saída",
      "w.discord.noise": "Supressão de ruído",
      "w.discord.echo": "Cancelamento de eco",
      "w.discord.gain": "Ganho automático"
    },
    "catalog": {
      "change page layouts": "mudar o layout das páginas",
      "rest the phone": "colocar o celular em repouso",
      "Skip buttons (10 and 30 seconds)": "Botões de salto (10 e 30 segundos)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Ajustes de voz ao tocar em um nome (volume e mudo por pessoa; seu microfone e sua saída)"
    }
  },
  "ro": {
    "strings": {
      "s.js.popup": "Pagină pop-up",
      "s.js.popupHint": "Nu apare la glisare; se deschide peste panou când o cere un widget sau un buton de pagină",
      "s.js.layoutOf": "Afișată în locul",
      "s.js.layoutOfHint": "Alt aspect al unei pagini: îi ia locul cât timp regula este activă",
      "s.js.layoutNone": "Nicio pagină (pagină separată)",
      "s.js.layoutRule": "cât timp această regulă este activă",
      "s.js.layoutPickRule": "Alege o regulă…",
      "s.js.tapOpens": "Atingerea acestui widget deschide",
      "s.js.tapNothing": "Nimic",
      "s.r.onlyWhileLayout": "Paginile care urmează această regulă sunt afișate cât timp este activă",
      "s.r.onlyWhileRest": "Ecran de noapte cât timp regula este activă; ecranul se stinge dacă telefonul nu câștigă încărcare",
      "w.discord.userVolume": "Volumul persoanei",
      "w.discord.userMute": "Dezactivează sunetul pentru mine",
      "w.discord.micVolume": "Volum microfon",
      "w.discord.outVolume": "Volum ieșire",
      "w.discord.micDevice": "Microfon",
      "w.discord.outDevice": "Dispozitiv de ieșire",
      "w.discord.noise": "Suprimare zgomot",
      "w.discord.echo": "Anulare ecou",
      "w.discord.gain": "Câștig automat"
    },
    "catalog": {
      "change page layouts": "schimbă aspectul paginilor",
      "rest the phone": "pune telefonul în repaus",
      "Skip buttons (10 and 30 seconds)": "Butoane de salt (10 și 30 de secunde)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Setări vocale la atingerea unui nume (volum și sunet oprit pentru fiecare; microfonul și ieșirea ta)"
    }
  },
  "nl": {
    "strings": {
      "s.js.popup": "Pop-uppagina",
      "s.js.popupHint": "Niet bij het vegen; opent over het paneel wanneer een widget of paginaknop erom vraagt",
      "s.js.layoutOf": "Getoond in plaats van",
      "s.js.layoutOfHint": "Een andere indeling van een pagina: neemt die plaats in zolang de regel actief is",
      "s.js.layoutNone": "Geen pagina (een eigen pagina)",
      "s.js.layoutRule": "zolang deze regel actief is",
      "s.js.layoutPickRule": "Kies een regel…",
      "s.js.tapOpens": "Tikken op deze widget opent",
      "s.js.tapNothing": "Niets",
      "s.r.onlyWhileLayout": "Pagina’s die deze regel volgen worden getoond zolang hij actief is",
      "s.r.onlyWhileRest": "Nachtscherm zolang de regel actief is; het scherm gaat uit als de telefoon niet bijlaadt",
      "w.discord.userVolume": "Volume van deze persoon",
      "w.discord.userMute": "Voor mij dempen",
      "w.discord.micVolume": "Microfoonvolume",
      "w.discord.outVolume": "Uitvoervolume",
      "w.discord.micDevice": "Microfoon",
      "w.discord.outDevice": "Uitvoerapparaat",
      "w.discord.noise": "Ruisonderdrukking",
      "w.discord.echo": "Echo-onderdrukking",
      "w.discord.gain": "Automatische versterking"
    },
    "catalog": {
      "change page layouts": "paginaindelingen wisselen",
      "rest the phone": "de telefoon laten rusten",
      "Skip buttons (10 and 30 seconds)": "Spoelknoppen (10 en 30 seconden)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Spraakinstellingen bij tikken op een naam (volume en dempen per persoon; je eigen microfoon en uitvoer)"
    }
  },
  "pl": {
    "strings": {
      "s.js.popup": "Strona wyskakująca",
      "s.js.popupHint": "Pomijana przy przesuwaniu; otwiera się nad panelem, gdy zażąda jej widżet lub przycisk strony",
      "s.js.layoutOf": "Pokazywana zamiast",
      "s.js.layoutOfHint": "Inny układ strony: zajmuje jej miejsce, gdy reguła jest aktywna",
      "s.js.layoutNone": "Żadnej (osobna strona)",
      "s.js.layoutRule": "gdy ta reguła jest aktywna",
      "s.js.layoutPickRule": "Wybierz regułę…",
      "s.js.tapOpens": "Dotknięcie tego widżetu otwiera",
      "s.js.tapNothing": "Nic",
      "s.r.onlyWhileLayout": "Strony powiązane z tą regułą są pokazywane, gdy jest aktywna",
      "s.r.onlyWhileRest": "Ekran nocny, gdy reguła jest aktywna; ekran gaśnie, jeśli telefon nie zyskuje energii",
      "w.discord.userVolume": "Głośność tej osoby",
      "w.discord.userMute": "Wycisz dla mnie",
      "w.discord.micVolume": "Głośność mikrofonu",
      "w.discord.outVolume": "Głośność wyjścia",
      "w.discord.micDevice": "Mikrofon",
      "w.discord.outDevice": "Urządzenie wyjściowe",
      "w.discord.noise": "Redukcja szumów",
      "w.discord.echo": "Usuwanie echa",
      "w.discord.gain": "Automatyczne wzmocnienie"
    },
    "catalog": {
      "change page layouts": "zmień układy stron",
      "rest the phone": "uśpij telefon",
      "Skip buttons (10 and 30 seconds)": "Przyciski przeskoku (10 i 30 sekund)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Ustawienia głosu po dotknięciu nazwy (głośność i wyciszenie osoby; twój mikrofon i wyjście)"
    }
  },
  "ru": {
    "strings": {
      "s.js.popup": "Всплывающая страница",
      "s.js.popupHint": "Не участвует в перелистывании; открывается поверх панели по запросу виджета или кнопки страницы",
      "s.js.layoutOf": "Показывается вместо",
      "s.js.layoutOfHint": "Другая раскладка страницы: занимает её место, пока правило активно",
      "s.js.layoutNone": "Нет (отдельная страница)",
      "s.js.layoutRule": "пока это правило активно",
      "s.js.layoutPickRule": "Выберите правило…",
      "s.js.tapOpens": "Нажатие на этот виджет открывает",
      "s.js.tapNothing": "Ничего",
      "s.r.onlyWhileLayout": "Страницы, связанные с этим правилом, показываются, пока оно активно",
      "s.r.onlyWhileRest": "Ночной экран, пока правило активно; экран выключается, если телефон не набирает заряд",
      "w.discord.userVolume": "Громкость участника",
      "w.discord.userMute": "Заглушить для меня",
      "w.discord.micVolume": "Громкость микрофона",
      "w.discord.outVolume": "Громкость вывода",
      "w.discord.micDevice": "Микрофон",
      "w.discord.outDevice": "Устройство вывода",
      "w.discord.noise": "Шумоподавление",
      "w.discord.echo": "Эхоподавление",
      "w.discord.gain": "Автоусиление"
    },
    "catalog": {
      "change page layouts": "менять раскладку страниц",
      "rest the phone": "отправить телефон отдыхать",
      "Skip buttons (10 and 30 seconds)": "Кнопки перемотки (10 и 30 секунд)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Настройки голоса по нажатию на имя (громкость и заглушение участника; ваш микрофон и вывод)"
    }
  },
  "el": {
    "strings": {
      "s.js.popup": "Αναδυόμενη σελίδα",
      "s.js.popupHint": "Δεν συμμετέχει στη σάρωση· ανοίγει πάνω από τον πίνακα όταν τη ζητήσει widget ή κουμπί σελίδας",
      "s.js.layoutOf": "Εμφανίζεται στη θέση της",
      "s.js.layoutOfHint": "Άλλη διάταξη μιας σελίδας: παίρνει τη θέση της όσο ο κανόνας είναι ενεργός",
      "s.js.layoutNone": "Καμία (ανεξάρτητη σελίδα)",
      "s.js.layoutRule": "όσο αυτός ο κανόνας είναι ενεργός",
      "s.js.layoutPickRule": "Επιλέξτε κανόνα…",
      "s.js.tapOpens": "Το πάτημα αυτού του widget ανοίγει",
      "s.js.tapNothing": "Τίποτα",
      "s.r.onlyWhileLayout": "Οι σελίδες που ακολουθούν αυτόν τον κανόνα εμφανίζονται όσο είναι ενεργός",
      "s.r.onlyWhileRest": "Νυχτερινή οθόνη όσο ο κανόνας είναι ενεργός· η οθόνη σβήνει αν το τηλέφωνο δεν κερδίζει φόρτιση",
      "w.discord.userVolume": "Ένταση του ατόμου",
      "w.discord.userMute": "Σίγαση για εμένα",
      "w.discord.micVolume": "Ένταση μικροφώνου",
      "w.discord.outVolume": "Ένταση εξόδου",
      "w.discord.micDevice": "Μικρόφωνο",
      "w.discord.outDevice": "Συσκευή εξόδου",
      "w.discord.noise": "Καταστολή θορύβου",
      "w.discord.echo": "Ακύρωση ηχούς",
      "w.discord.gain": "Αυτόματη απολαβή"
    },
    "catalog": {
      "change page layouts": "αλλαγή διάταξης σελίδων",
      "rest the phone": "ανάπαυση του τηλεφώνου",
      "Skip buttons (10 and 30 seconds)": "Κουμπιά μετάβασης (10 και 30 δευτερόλεπτα)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Ρυθμίσεις φωνής με πάτημα σε όνομα (ένταση και σίγαση ανά άτομο· το μικρόφωνο και η έξοδός σας)"
    }
  },
  "vi": {
    "strings": {
      "s.js.popup": "Trang bật lên",
      "s.js.popupHint": "Không nằm trong thao tác vuốt; mở đè lên bảng khi widget hoặc nút trang yêu cầu",
      "s.js.layoutOf": "Hiển thị thay cho",
      "s.js.layoutOfHint": "Một bố cục khác của trang: thế chỗ trang đó khi quy tắc đang hoạt động",
      "s.js.layoutNone": "Không trang nào (trang riêng)",
      "s.js.layoutRule": "khi quy tắc này đang hoạt động",
      "s.js.layoutPickRule": "Chọn quy tắc…",
      "s.js.tapOpens": "Chạm vào widget này sẽ mở",
      "s.js.tapNothing": "Không có gì",
      "s.r.onlyWhileLayout": "Các trang theo quy tắc này được hiển thị khi quy tắc đang hoạt động",
      "s.r.onlyWhileRest": "Màn hình ban đêm khi quy tắc đang hoạt động; màn hình tắt nếu điện thoại không được nạp thêm pin",
      "w.discord.userVolume": "Âm lượng của người này",
      "w.discord.userMute": "Tắt tiếng với riêng tôi",
      "w.discord.micVolume": "Âm lượng micrô",
      "w.discord.outVolume": "Âm lượng đầu ra",
      "w.discord.micDevice": "Micrô",
      "w.discord.outDevice": "Thiết bị đầu ra",
      "w.discord.noise": "Khử tiếng ồn",
      "w.discord.echo": "Khử tiếng vọng",
      "w.discord.gain": "Tự động khuếch đại"
    },
    "catalog": {
      "change page layouts": "đổi bố cục trang",
      "rest the phone": "cho điện thoại nghỉ",
      "Skip buttons (10 and 30 seconds)": "Nút tua (10 và 30 giây)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Cài đặt thoại khi chạm vào tên (âm lượng và tắt tiếng từng người; micrô và đầu ra của bạn)"
    }
  },
  "zh": {
    "strings": {
      "s.js.popup": "弹出页面",
      "s.js.popupHint": "不参与滑动切换；当小组件或页面按钮调用时在面板上层打开",
      "s.js.layoutOf": "代替显示",
      "s.js.layoutOfHint": "页面的另一种布局：规则生效期间占据该页面的位置",
      "s.js.layoutNone": "无（独立页面）",
      "s.js.layoutRule": "当此规则生效时",
      "s.js.layoutPickRule": "选择规则…",
      "s.js.tapOpens": "点按此小组件打开",
      "s.js.tapNothing": "无",
      "s.r.onlyWhileLayout": "跟随此规则的页面在规则生效期间显示",
      "s.r.onlyWhileRest": "规则生效期间显示夜间屏幕；如果手机电量没有增加，则关闭屏幕",
      "w.discord.userVolume": "对方音量",
      "w.discord.userMute": "仅对我静音",
      "w.discord.micVolume": "麦克风音量",
      "w.discord.outVolume": "输出音量",
      "w.discord.micDevice": "麦克风",
      "w.discord.outDevice": "输出设备",
      "w.discord.noise": "噪声抑制",
      "w.discord.echo": "回声消除",
      "w.discord.gain": "自动增益"
    },
    "catalog": {
      "change page layouts": "切换页面布局",
      "rest the phone": "让手机休息",
      "Skip buttons (10 and 30 seconds)": "跳转按钮（10 秒和 30 秒）",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "点按名字时显示语音设置（每个人的音量和静音；自己的麦克风和输出）"
    }
  },
  "ja": {
    "strings": {
      "s.js.popup": "ポップアップページ",
      "s.js.popupHint": "スワイプには含まれず、ウィジェットやページボタンから呼び出すとパネルの上に開きます",
      "s.js.layoutOf": "次のページの代わりに表示",
      "s.js.layoutOfHint": "ページの別レイアウト：ルールが有効な間、そのページの位置に表示されます",
      "s.js.layoutNone": "なし（独立したページ）",
      "s.js.layoutRule": "このルールが有効な間",
      "s.js.layoutPickRule": "ルールを選択…",
      "s.js.tapOpens": "このウィジェットをタップすると開く",
      "s.js.tapNothing": "なし",
      "s.r.onlyWhileLayout": "このルールに連動するページは、有効な間表示されます",
      "s.r.onlyWhileRest": "ルールが有効な間はナイト画面。充電が増えていない場合は画面を消します",
      "w.discord.userVolume": "相手の音量",
      "w.discord.userMute": "自分だけミュート",
      "w.discord.micVolume": "マイク音量",
      "w.discord.outVolume": "出力音量",
      "w.discord.micDevice": "マイク",
      "w.discord.outDevice": "出力デバイス",
      "w.discord.noise": "ノイズ抑制",
      "w.discord.echo": "エコー除去",
      "w.discord.gain": "自動ゲイン"
    },
    "catalog": {
      "change page layouts": "ページレイアウトを切り替える",
      "rest the phone": "スマホを休ませる",
      "Skip buttons (10 and 30 seconds)": "スキップボタン（10秒と30秒）",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "名前をタップすると音声設定を表示（相手ごとの音量とミュート、自分のマイクと出力）"
    }
  },
  "ko": {
    "strings": {
      "s.js.popup": "팝업 페이지",
      "s.js.popupHint": "스와이프에서 제외되며 위젯이나 페이지 버튼이 요청하면 패널 위에 열립니다",
      "s.js.layoutOf": "다음 대신 표시",
      "s.js.layoutOfHint": "페이지의 다른 레이아웃: 규칙이 활성인 동안 그 페이지 자리를 차지합니다",
      "s.js.layoutNone": "없음 (독립 페이지)",
      "s.js.layoutRule": "이 규칙이 활성인 동안",
      "s.js.layoutPickRule": "규칙 선택…",
      "s.js.tapOpens": "이 위젯을 누르면 열기",
      "s.js.tapNothing": "없음",
      "s.r.onlyWhileLayout": "이 규칙을 따르는 페이지는 규칙이 활성인 동안 표시됩니다",
      "s.r.onlyWhileRest": "규칙이 활성인 동안 야간 화면; 휴대폰 충전량이 늘지 않으면 화면이 꺼집니다",
      "w.discord.userVolume": "상대 음량",
      "w.discord.userMute": "나에게만 음소거",
      "w.discord.micVolume": "마이크 음량",
      "w.discord.outVolume": "출력 음량",
      "w.discord.micDevice": "마이크",
      "w.discord.outDevice": "출력 장치",
      "w.discord.noise": "소음 억제",
      "w.discord.echo": "에코 제거",
      "w.discord.gain": "자동 게인"
    },
    "catalog": {
      "change page layouts": "페이지 레이아웃 바꾸기",
      "rest the phone": "휴대폰 쉬게 하기",
      "Skip buttons (10 and 30 seconds)": "건너뛰기 버튼 (10초와 30초)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "이름을 누르면 음성 설정 표시 (사람별 음량과 음소거, 내 마이크와 출력)"
    }
  },
  "id": {
    "strings": {
      "s.js.popup": "Halaman popup",
      "s.js.popupHint": "Tidak ikut digeser; terbuka di atas panel saat widget atau tombol halaman memintanya",
      "s.js.layoutOf": "Ditampilkan menggantikan",
      "s.js.layoutOfHint": "Tata letak lain dari sebuah halaman: menempati posisinya selama aturan aktif",
      "s.js.layoutNone": "Tidak ada (halaman tersendiri)",
      "s.js.layoutRule": "selama aturan ini aktif",
      "s.js.layoutPickRule": "Pilih aturan…",
      "s.js.tapOpens": "Mengetuk widget ini membuka",
      "s.js.tapNothing": "Tidak ada",
      "s.r.onlyWhileLayout": "Halaman yang mengikuti aturan ini ditampilkan selama aturan aktif",
      "s.r.onlyWhileRest": "Layar malam selama aturan aktif; layar mati jika daya ponsel tidak bertambah",
      "w.discord.userVolume": "Volume orang ini",
      "w.discord.userMute": "Bisukan untuk saya",
      "w.discord.micVolume": "Volume mikrofon",
      "w.discord.outVolume": "Volume keluaran",
      "w.discord.micDevice": "Mikrofon",
      "w.discord.outDevice": "Perangkat keluaran",
      "w.discord.noise": "Peredam bising",
      "w.discord.echo": "Peredam gema",
      "w.discord.gain": "Penguatan otomatis"
    },
    "catalog": {
      "change page layouts": "ubah tata letak halaman",
      "rest the phone": "istirahatkan ponsel",
      "Skip buttons (10 and 30 seconds)": "Tombol lompat (10 dan 30 detik)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Pengaturan suara saat mengetuk nama (volume dan bisu per orang; mikrofon dan keluaran Anda)"
    }
  },
  "th": {
    "strings": {
      "s.js.popup": "หน้าป๊อปอัป",
      "s.js.popupHint": "ไม่รวมในการปัด จะเปิดทับแผงเมื่อวิดเจ็ตหรือปุ่มหน้าเรียกใช้",
      "s.js.layoutOf": "แสดงแทน",
      "s.js.layoutOfHint": "เลย์เอาต์อีกแบบของหน้า: เข้าแทนที่หน้านั้นขณะที่กฎทำงาน",
      "s.js.layoutNone": "ไม่มี (หน้าแยกต่างหาก)",
      "s.js.layoutRule": "ขณะที่กฎนี้ทำงาน",
      "s.js.layoutPickRule": "เลือกกฎ…",
      "s.js.tapOpens": "แตะวิดเจ็ตนี้เพื่อเปิด",
      "s.js.tapNothing": "ไม่มี",
      "s.r.onlyWhileLayout": "หน้าที่ผูกกับกฎนี้จะแสดงขณะที่กฎทำงาน",
      "s.r.onlyWhileRest": "แสดงหน้าจอกลางคืนขณะที่กฎทำงาน และปิดหน้าจอหากแบตเตอรี่โทรศัพท์ไม่เพิ่มขึ้น",
      "w.discord.userVolume": "ระดับเสียงของคนนี้",
      "w.discord.userMute": "ปิดเสียงเฉพาะฉัน",
      "w.discord.micVolume": "ระดับเสียงไมโครโฟน",
      "w.discord.outVolume": "ระดับเสียงขาออก",
      "w.discord.micDevice": "ไมโครโฟน",
      "w.discord.outDevice": "อุปกรณ์ขาออก",
      "w.discord.noise": "ตัดเสียงรบกวน",
      "w.discord.echo": "ตัดเสียงสะท้อน",
      "w.discord.gain": "ปรับระดับเสียงอัตโนมัติ"
    },
    "catalog": {
      "change page layouts": "เปลี่ยนเลย์เอาต์ของหน้า",
      "rest the phone": "ให้โทรศัพท์พัก",
      "Skip buttons (10 and 30 seconds)": "ปุ่มข้าม (10 และ 30 วินาที)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "ตั้งค่าเสียงเมื่อแตะชื่อ (ระดับเสียงและปิดเสียงรายคน ไมโครโฟนและเสียงออกของคุณ)"
    }
  },
  "uk": {
    "strings": {
      "s.js.popup": "Спливна сторінка",
      "s.js.popupHint": "Не бере участі в гортанні; відкривається поверх панелі на запит віджета або кнопки сторінки",
      "s.js.layoutOf": "Показується замість",
      "s.js.layoutOfHint": "Інший макет сторінки: займає її місце, поки правило активне",
      "s.js.layoutNone": "Немає (окрема сторінка)",
      "s.js.layoutRule": "поки це правило активне",
      "s.js.layoutPickRule": "Виберіть правило…",
      "s.js.tapOpens": "Дотик до цього віджета відкриває",
      "s.js.tapNothing": "Нічого",
      "s.r.onlyWhileLayout": "Сторінки, пов’язані з цим правилом, показуються, поки воно активне",
      "s.r.onlyWhileRest": "Нічний екран, поки правило активне; екран вимикається, якщо телефон не набирає заряд",
      "w.discord.userVolume": "Гучність учасника",
      "w.discord.userMute": "Вимкнути звук для мене",
      "w.discord.micVolume": "Гучність мікрофона",
      "w.discord.outVolume": "Гучність виводу",
      "w.discord.micDevice": "Мікрофон",
      "w.discord.outDevice": "Пристрій виводу",
      "w.discord.noise": "Шумозаглушення",
      "w.discord.echo": "Придушення відлуння",
      "w.discord.gain": "Автопідсилення"
    },
    "catalog": {
      "change page layouts": "змінювати макет сторінок",
      "rest the phone": "відправити телефон відпочити",
      "Skip buttons (10 and 30 seconds)": "Кнопки перемотування (10 і 30 секунд)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Налаштування голосу при дотику до імені (гучність і вимкнення звуку учасника; ваш мікрофон і вивід)"
    }
  },
  "hi": {
    "strings": {
      "s.js.popup": "पॉपअप पेज",
      "s.js.popupHint": "स्वाइप में शामिल नहीं; विजेट या पेज बटन के बुलाने पर पैनल के ऊपर खुलता है",
      "s.js.layoutOf": "इसकी जगह दिखाएँ",
      "s.js.layoutOfHint": "पेज का दूसरा लेआउट: नियम सक्रिय रहने तक उस पेज की जगह लेता है",
      "s.js.layoutNone": "कोई नहीं (अलग पेज)",
      "s.js.layoutRule": "जब तक यह नियम सक्रिय है",
      "s.js.layoutPickRule": "नियम चुनें…",
      "s.js.tapOpens": "इस विजेट पर टैप करने से खुलता है",
      "s.js.tapNothing": "कुछ नहीं",
      "s.r.onlyWhileLayout": "इस नियम से जुड़े पेज नियम सक्रिय रहने तक दिखते हैं",
      "s.r.onlyWhileRest": "नियम सक्रिय रहने तक रात्रि स्क्रीन; फ़ोन का चार्ज न बढ़ रहा हो तो स्क्रीन बंद हो जाती है",
      "w.discord.userVolume": "इनकी आवाज़",
      "w.discord.userMute": "केवल मेरे लिए म्यूट",
      "w.discord.micVolume": "माइक की आवाज़",
      "w.discord.outVolume": "आउटपुट आवाज़",
      "w.discord.micDevice": "माइक्रोफ़ोन",
      "w.discord.outDevice": "आउटपुट डिवाइस",
      "w.discord.noise": "शोर कम करना",
      "w.discord.echo": "इको हटाना",
      "w.discord.gain": "स्वचालित गेन"
    },
    "catalog": {
      "change page layouts": "पेज लेआउट बदलें",
      "rest the phone": "फ़ोन को आराम दें",
      "Skip buttons (10 and 30 seconds)": "आगे-पीछे बटन (10 और 30 सेकंड)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "नाम पर टैप करने पर आवाज़ सेटिंग (हर व्यक्ति की आवाज़ और म्यूट; आपका माइक और आउटपुट)"
    }
  },
  "cs": {
    "strings": {
      "s.js.popup": "Vyskakovací stránka",
      "s.js.popupHint": "Není součástí posouvání; otevře se přes panel, když ji vyžádá widget nebo tlačítko stránky",
      "s.js.layoutOf": "Zobrazit místo",
      "s.js.layoutOfHint": "Jiné rozložení stránky: zabírá její místo, dokud je pravidlo aktivní",
      "s.js.layoutNone": "Žádná (samostatná stránka)",
      "s.js.layoutRule": "dokud je toto pravidlo aktivní",
      "s.js.layoutPickRule": "Vyberte pravidlo…",
      "s.js.tapOpens": "Klepnutí na tento widget otevře",
      "s.js.tapNothing": "Nic",
      "s.r.onlyWhileLayout": "Stránky navázané na toto pravidlo se zobrazují, dokud je aktivní",
      "s.r.onlyWhileRest": "Noční obrazovka, dokud je pravidlo aktivní; pokud telefonu nepřibývá energie, obrazovka se vypne",
      "w.discord.userVolume": "Hlasitost této osoby",
      "w.discord.userMute": "Ztlumit jen pro mě",
      "w.discord.micVolume": "Hlasitost mikrofonu",
      "w.discord.outVolume": "Hlasitost výstupu",
      "w.discord.micDevice": "Mikrofon",
      "w.discord.outDevice": "Výstupní zařízení",
      "w.discord.noise": "Potlačení šumu",
      "w.discord.echo": "Potlačení ozvěny",
      "w.discord.gain": "Automatické zesílení"
    },
    "catalog": {
      "change page layouts": "měnit rozložení stránek",
      "rest the phone": "nechat telefon odpočívat",
      "Skip buttons (10 and 30 seconds)": "Tlačítka přeskočení (10 a 30 sekund)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "Nastavení hlasu po klepnutí na jméno (hlasitost a ztlumení osoby; váš mikrofon a výstup)"
    }
  },
  "ar": {
    "strings": {
      "s.js.popup": "صفحة منبثقة",
      "s.js.popupHint": "خارج التمرير؛ تُفتح فوق اللوحة عندما تطلبها أداة أو زر صفحة",
      "s.js.layoutOf": "تُعرض بدلًا من",
      "s.js.layoutOfHint": "تخطيط آخر لصفحة: يأخذ مكانها ما دامت القاعدة نشطة",
      "s.js.layoutNone": "لا شيء (صفحة مستقلة)",
      "s.js.layoutRule": "ما دامت هذه القاعدة نشطة",
      "s.js.layoutPickRule": "اختر قاعدة…",
      "s.js.tapOpens": "النقر على هذه الأداة يفتح",
      "s.js.tapNothing": "لا شيء",
      "s.r.onlyWhileLayout": "تُعرض الصفحات المرتبطة بهذه القاعدة ما دامت نشطة",
      "s.r.onlyWhileRest": "شاشة ليلية ما دامت القاعدة نشطة؛ وتنطفئ الشاشة إذا لم يكن شحن الهاتف يزداد",
      "w.discord.userVolume": "مستوى صوت الشخص",
      "w.discord.userMute": "كتم الصوت لي فقط",
      "w.discord.micVolume": "مستوى صوت الميكروفون",
      "w.discord.outVolume": "مستوى صوت الإخراج",
      "w.discord.micDevice": "الميكروفون",
      "w.discord.outDevice": "جهاز الإخراج",
      "w.discord.noise": "إزالة الضوضاء",
      "w.discord.echo": "إلغاء الصدى",
      "w.discord.gain": "التحكم التلقائي بالكسب"
    },
    "catalog": {
      "change page layouts": "تغيير تخطيط الصفحات",
      "rest the phone": "إراحة الهاتف",
      "Skip buttons (10 and 30 seconds)": "أزرار التخطي (10 و30 ثانية)",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "إعدادات الصوت عند النقر على اسم (مستوى الصوت والكتم لكل شخص؛ الميكروفون والإخراج الخاصان بك)"
    }
  },
  "zh-Hant": {
    "strings": {
      "s.js.popup": "彈出頁面",
      "s.js.popupHint": "不參與滑動切換；當小工具或頁面按鈕呼叫時在面板上層開啟",
      "s.js.layoutOf": "代替顯示",
      "s.js.layoutOfHint": "頁面的另一種版面：規則作用期間佔用該頁面的位置",
      "s.js.layoutNone": "無（獨立頁面）",
      "s.js.layoutRule": "當此規則作用時",
      "s.js.layoutPickRule": "選擇規則…",
      "s.js.tapOpens": "點按此小工具開啟",
      "s.js.tapNothing": "無",
      "s.r.onlyWhileLayout": "跟隨此規則的頁面在規則作用期間顯示",
      "s.r.onlyWhileRest": "規則作用期間顯示夜間畫面；如果手機電量沒有增加，就關閉螢幕",
      "w.discord.userVolume": "對方音量",
      "w.discord.userMute": "僅對我靜音",
      "w.discord.micVolume": "麥克風音量",
      "w.discord.outVolume": "輸出音量",
      "w.discord.micDevice": "麥克風",
      "w.discord.outDevice": "輸出裝置",
      "w.discord.noise": "雜訊抑制",
      "w.discord.echo": "回音消除",
      "w.discord.gain": "自動增益"
    },
    "catalog": {
      "change page layouts": "切換頁面版面",
      "rest the phone": "讓手機休息",
      "Skip buttons (10 and 30 seconds)": "跳轉按鈕（10 秒與 30 秒）",
      "Voice settings when you tap a name (volume and mute per person; your own microphone and output)": "點按名字時顯示語音設定（每個人的音量與靜音；自己的麥克風與輸出）"
    }
  }
}));
