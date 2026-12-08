// PhoneBox interface translations for the game library's own folders. See docs/DEVELOPMENT.md for the locale checks.
// Merged deeply into the other packs: a plain top-level assign would replace whole language entries.
function pbGameFoldersMerge(prev, extra) {
  const next = { ...prev };
  for (const [lang, pack] of Object.entries(extra)) {
    const old = next[lang] || {};
    next[lang] = {
      ...old,
      ...(pack.strings && { strings: { ...old.strings, ...pack.strings } }),
      ...(pack.catalog && { catalog: { ...old.catalog, ...pack.catalog } }),
      ...(pack.panel && { panel: { ...old.panel, ...pack.panel } }),
    };
  }
  return next;
}
window.PhoneBoxLocaleData = Object.assign(pbGameFoldersMerge(window.PhoneBoxLocaleData || {}, {
    "en": {
    "strings": {
      "s.js.chooseFolder": "Choose folder…"
    }
  },
  "tr": {
    "strings": {
      "s.js.chooseFolder": "Klasör seç…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Oyunlarınızın klasörleri (her satıra bir tane)",
      "Also start games from your folders that other accounts on this computer could change": "Bu bilgisayardaki diğer hesapların değiştirebileceği klasörlerinizdeki oyunları da başlat"
    }
  },
  "de": {
    "strings": {
      "s.js.chooseFolder": "Ordner wählen…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Ordner mit deinen Spielen (einer pro Zeile)",
      "Also start games from your folders that other accounts on this computer could change": "Auch Spiele aus deinen Ordnern starten, die andere Konten dieses Computers ändern könnten"
    }
  },
  "fr": {
    "strings": {
      "s.js.chooseFolder": "Choisir un dossier…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Dossiers de vos jeux (un par ligne)",
      "Also start games from your folders that other accounts on this computer could change": "Lancer aussi les jeux de vos dossiers que d’autres comptes de cet ordinateur peuvent modifier"
    }
  },
  "es": {
    "strings": {
      "s.js.chooseFolder": "Elegir carpeta…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Carpetas con tus juegos (una por línea)",
      "Also start games from your folders that other accounts on this computer could change": "Abrir también los juegos de tus carpetas aunque otras cuentas de este equipo puedan cambiarlas"
    }
  },
  "it": {
    "strings": {
      "s.js.chooseFolder": "Scegli cartella…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Cartelle con i tuoi giochi (una per riga)",
      "Also start games from your folders that other accounts on this computer could change": "Avvia anche i giochi delle tue cartelle che altri account di questo computer potrebbero modificare"
    }
  },
  "pt": {
    "strings": {
      "s.js.chooseFolder": "Escolher pasta…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Pastas com os seus jogos (uma por linha)",
      "Also start games from your folders that other accounts on this computer could change": "Iniciar também jogos das suas pastas que outras contas deste computador possam alterar"
    }
  },
  "pt-BR": {
    "strings": {
      "s.js.chooseFolder": "Escolher pasta…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Pastas com seus jogos (uma por linha)",
      "Also start games from your folders that other accounts on this computer could change": "Iniciar também jogos das suas pastas que outras contas deste computador possam alterar"
    }
  },
  "ro": {
    "strings": {
      "s.js.chooseFolder": "Alege dosarul…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Dosarele cu jocurile tale (unul pe rând)",
      "Also start games from your folders that other accounts on this computer could change": "Pornește și jocurile din dosarele tale pe care alte conturi de pe acest computer le pot modifica"
    }
  },
  "nl": {
    "strings": {
      "s.js.chooseFolder": "Map kiezen…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Mappen met je games (één per regel)",
      "Also start games from your folders that other accounts on this computer could change": "Ook games uit je mappen starten die andere accounts op deze computer kunnen wijzigen"
    }
  },
  "pl": {
    "strings": {
      "s.js.chooseFolder": "Wybierz folder…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Foldery z grami (jeden w wierszu)",
      "Also start games from your folders that other accounts on this computer could change": "Uruchamiaj też gry z Twoich folderów, które mogą zmieniać inne konta na tym komputerze"
    }
  },
  "ru": {
    "strings": {
      "s.js.chooseFolder": "Выбрать папку…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Папки с вашими играми (по одной в строке)",
      "Also start games from your folders that other accounts on this computer could change": "Запускать и игры из ваших папок, которые могут изменять другие учётные записи этого компьютера"
    }
  },
  "el": {
    "strings": {
      "s.js.chooseFolder": "Επιλογή φακέλου…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Φάκελοι με τα παιχνίδια σας (ένας ανά γραμμή)",
      "Also start games from your folders that other accounts on this computer could change": "Εκκίνηση και παιχνιδιών από φακέλους σας που μπορούν να αλλάξουν άλλοι λογαριασμοί του υπολογιστή"
    }
  },
  "vi": {
    "strings": {
      "s.js.chooseFolder": "Chọn thư mục…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Thư mục chứa trò chơi (mỗi dòng một thư mục)",
      "Also start games from your folders that other accounts on this computer could change": "Cũng mở trò chơi trong thư mục của bạn mà tài khoản khác trên máy này có thể thay đổi"
    }
  },
  "zh": {
    "strings": {
      "s.js.chooseFolder": "选择文件夹…"
    },
    "catalog": {
      "Folders with your games (one per line)": "游戏文件夹（每行一个）",
      "Also start games from your folders that other accounts on this computer could change": "即使此电脑上的其他账户可以修改，也启动你的文件夹中的游戏"
    }
  },
  "ja": {
    "strings": {
      "s.js.chooseFolder": "フォルダーを選択…"
    },
    "catalog": {
      "Folders with your games (one per line)": "ゲームのフォルダー（1 行に 1 つ）",
      "Also start games from your folders that other accounts on this computer could change": "このコンピューターの他のアカウントが変更できるフォルダーのゲームも起動する"
    }
  },
  "ko": {
    "strings": {
      "s.js.chooseFolder": "폴더 선택…"
    },
    "catalog": {
      "Folders with your games (one per line)": "게임 폴더(한 줄에 하나)",
      "Also start games from your folders that other accounts on this computer could change": "이 컴퓨터의 다른 계정이 바꿀 수 있는 폴더의 게임도 실행"
    }
  },
  "id": {
    "strings": {
      "s.js.chooseFolder": "Pilih folder…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Folder berisi game Anda (satu per baris)",
      "Also start games from your folders that other accounts on this computer could change": "Jalankan juga game dari folder Anda yang dapat diubah akun lain di komputer ini"
    }
  },
  "th": {
    "strings": {
      "s.js.chooseFolder": "เลือกโฟลเดอร์…"
    },
    "catalog": {
      "Folders with your games (one per line)": "โฟลเดอร์เกมของคุณ (บรรทัดละหนึ่ง)",
      "Also start games from your folders that other accounts on this computer could change": "เปิดเกมจากโฟลเดอร์ของคุณที่บัญชีอื่นในคอมพิวเตอร์นี้แก้ไขได้ด้วย"
    }
  },
  "uk": {
    "strings": {
      "s.js.chooseFolder": "Вибрати теку…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Теки з вашими іграми (по одній у рядку)",
      "Also start games from your folders that other accounts on this computer could change": "Запускати й ігри з ваших тек, які можуть змінювати інші облікові записи цього комп’ютера"
    }
  },
  "hi": {
    "strings": {
      "s.js.chooseFolder": "फ़ोल्डर चुनें…"
    },
    "catalog": {
      "Folders with your games (one per line)": "आपके गेम वाले फ़ोल्डर (हर पंक्ति में एक)",
      "Also start games from your folders that other accounts on this computer could change": "आपके उन फ़ोल्डरों के गेम भी चलाएँ जिन्हें इस कंप्यूटर के दूसरे खाते बदल सकते हैं"
    }
  },
  "cs": {
    "strings": {
      "s.js.chooseFolder": "Vybrat složku…"
    },
    "catalog": {
      "Folders with your games (one per line)": "Složky s vašimi hrami (jedna na řádek)",
      "Also start games from your folders that other accounts on this computer could change": "Spouštět i hry z vašich složek, které mohou měnit jiné účty v tomto počítači"
    }
  },
  "ar": {
    "strings": {
      "s.js.chooseFolder": "اختيار مجلد…"
    },
    "catalog": {
      "Folders with your games (one per line)": "مجلدات ألعابك (واحد في كل سطر)",
      "Also start games from your folders that other accounts on this computer could change": "تشغيل ألعاب مجلداتك أيضًا حتى لو أمكن لحسابات أخرى على هذا الكمبيوتر تغييرها"
    }
  },
  "zh-Hant": {
    "strings": {
      "s.js.chooseFolder": "選擇資料夾…"
    },
    "catalog": {
      "Folders with your games (one per line)": "遊戲資料夾（每行一個）",
      "Also start games from your folders that other accounts on this computer could change": "即使此電腦的其他帳戶可以變更，也啟動你資料夾中的遊戲"
    }
  }
}));
