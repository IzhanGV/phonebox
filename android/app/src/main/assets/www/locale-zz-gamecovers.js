// PhoneBox interface translations for your own game covers. See docs/DEVELOPMENT.md for the locale checks.
// Merged deeply into the other packs: a plain top-level assign would replace whole language entries.
function pbGameCoversMerge(prev, extra) {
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
window.PhoneBoxLocaleData = Object.assign(pbGameCoversMerge(window.PhoneBoxLocaleData || {}, {
      "en": {
    "strings": {
      "s.js.coverSaved": "Cover saved",
      "s.js.coverRemoved": "Cover removed",
      "s.js.coverHint": "It fills the game’s button on the phone; a tall picture fits best."
    }
  },
  "tr": {
    "strings": {
      "s.js.coverSaved": "Kapak kaydedildi",
      "s.js.coverRemoved": "Kapak kaldırıldı",
      "s.js.coverHint": "Telefonda oyunun düğmesini doldurur; dikey bir resim en iyi sığar."
    },
    "catalog": {
      "Your own picture for a game's button": "Bir oyunun düğmesi için kendi resminiz"
    }
  },
  "de": {
    "strings": {
      "s.js.coverSaved": "Cover gespeichert",
      "s.js.coverRemoved": "Cover entfernt",
      "s.js.coverHint": "Es füllt die Taste des Spiels auf dem Telefon; ein Hochformat passt am besten."
    },
    "catalog": {
      "Your own picture for a game's button": "Eigenes Bild für die Taste eines Spiels"
    }
  },
  "fr": {
    "strings": {
      "s.js.coverSaved": "Jaquette enregistrée",
      "s.js.coverRemoved": "Jaquette supprimée",
      "s.js.coverHint": "Elle remplit le bouton du jeu sur le téléphone ; une image verticale convient le mieux."
    },
    "catalog": {
      "Your own picture for a game's button": "Votre propre image pour le bouton d’un jeu"
    }
  },
  "es": {
    "strings": {
      "s.js.coverSaved": "Portada guardada",
      "s.js.coverRemoved": "Portada quitada",
      "s.js.coverHint": "Llena el botón del juego en el teléfono; queda mejor una imagen vertical."
    },
    "catalog": {
      "Your own picture for a game's button": "Tu propia imagen para el botón de un juego"
    }
  },
  "it": {
    "strings": {
      "s.js.coverSaved": "Copertina salvata",
      "s.js.coverRemoved": "Copertina rimossa",
      "s.js.coverHint": "Riempie il pulsante del gioco sul telefono; sta meglio un’immagine verticale."
    },
    "catalog": {
      "Your own picture for a game's button": "La tua immagine per il pulsante di un gioco"
    }
  },
  "pt": {
    "strings": {
      "s.js.coverSaved": "Capa guardada",
      "s.js.coverRemoved": "Capa removida",
      "s.js.coverHint": "Preenche o botão do jogo no telefone; uma imagem vertical fica melhor."
    },
    "catalog": {
      "Your own picture for a game's button": "A sua própria imagem para o botão de um jogo"
    }
  },
  "pt-BR": {
    "strings": {
      "s.js.coverSaved": "Capa salva",
      "s.js.coverRemoved": "Capa removida",
      "s.js.coverHint": "Preenche o botão do jogo no celular; uma imagem vertical fica melhor."
    },
    "catalog": {
      "Your own picture for a game's button": "Sua própria imagem para o botão de um jogo"
    }
  },
  "ro": {
    "strings": {
      "s.js.coverSaved": "Coperta a fost salvată",
      "s.js.coverRemoved": "Coperta a fost eliminată",
      "s.js.coverHint": "Umple butonul jocului pe telefon; o imagine verticală se potrivește cel mai bine."
    },
    "catalog": {
      "Your own picture for a game's button": "Imaginea ta pentru butonul unui joc"
    }
  },
  "nl": {
    "strings": {
      "s.js.coverSaved": "Omslag opgeslagen",
      "s.js.coverRemoved": "Omslag verwijderd",
      "s.js.coverHint": "Ze vult de knop van het spel op de telefoon; een staande afbeelding past het best."
    },
    "catalog": {
      "Your own picture for a game's button": "Je eigen afbeelding voor de knop van een spel"
    }
  },
  "pl": {
    "strings": {
      "s.js.coverSaved": "Okładka zapisana",
      "s.js.coverRemoved": "Okładka usunięta",
      "s.js.coverHint": "Wypełnia przycisk gry na telefonie; najlepiej pasuje pionowy obraz."
    },
    "catalog": {
      "Your own picture for a game's button": "Własny obraz na przycisku gry"
    }
  },
  "ru": {
    "strings": {
      "s.js.coverSaved": "Обложка сохранена",
      "s.js.coverRemoved": "Обложка удалена",
      "s.js.coverHint": "Заполняет кнопку игры на телефоне; лучше всего подходит вертикальная картинка."
    },
    "catalog": {
      "Your own picture for a game's button": "Своя картинка для кнопки игры"
    }
  },
  "el": {
    "strings": {
      "s.js.coverSaved": "Το εξώφυλλο αποθηκεύτηκε",
      "s.js.coverRemoved": "Το εξώφυλλο αφαιρέθηκε",
      "s.js.coverHint": "Γεμίζει το κουμπί του παιχνιδιού στο τηλέφωνο· ταιριάζει καλύτερα μια κατακόρυφη εικόνα."
    },
    "catalog": {
      "Your own picture for a game's button": "Δική σας εικόνα για το κουμπί ενός παιχνιδιού"
    }
  },
  "vi": {
    "strings": {
      "s.js.coverSaved": "Đã lưu ảnh bìa",
      "s.js.coverRemoved": "Đã xóa ảnh bìa",
      "s.js.coverHint": "Ảnh lấp đầy nút của trò chơi trên điện thoại; ảnh dọc là hợp nhất."
    },
    "catalog": {
      "Your own picture for a game's button": "Ảnh của riêng bạn cho nút của một trò chơi"
    }
  },
  "zh": {
    "strings": {
      "s.js.coverSaved": "封面已保存",
      "s.js.coverRemoved": "封面已移除",
      "s.js.coverHint": "图片会铺满手机上的游戏按钮；竖向图片效果最好。"
    },
    "catalog": {
      "Your own picture for a game's button": "为游戏按钮设置自己的图片"
    }
  },
  "ja": {
    "strings": {
      "s.js.coverSaved": "カバーを保存しました",
      "s.js.coverRemoved": "カバーを削除しました",
      "s.js.coverHint": "スマホのゲームボタン全体に表示されます。縦長の画像が最適です。"
    },
    "catalog": {
      "Your own picture for a game's button": "ゲームのボタンに使う自分の画像"
    }
  },
  "ko": {
    "strings": {
      "s.js.coverSaved": "표지를 저장했습니다",
      "s.js.coverRemoved": "표지를 삭제했습니다",
      "s.js.coverHint": "휴대폰의 게임 버튼을 가득 채웁니다. 세로 사진이 가장 잘 맞습니다."
    },
    "catalog": {
      "Your own picture for a game's button": "게임 버튼에 쓸 내 사진"
    }
  },
  "id": {
    "strings": {
      "s.js.coverSaved": "Sampul disimpan",
      "s.js.coverRemoved": "Sampul dihapus",
      "s.js.coverHint": "Gambar mengisi tombol game di ponsel; gambar tegak paling pas."
    },
    "catalog": {
      "Your own picture for a game's button": "Gambar Anda sendiri untuk tombol sebuah game"
    }
  },
  "th": {
    "strings": {
      "s.js.coverSaved": "บันทึกปกแล้ว",
      "s.js.coverRemoved": "ลบปกแล้ว",
      "s.js.coverHint": "รูปจะเต็มปุ่มเกมบนโทรศัพท์ รูปแนวตั้งจะพอดีที่สุด"
    },
    "catalog": {
      "Your own picture for a game's button": "รูปของคุณเองสำหรับปุ่มเกม"
    }
  },
  "uk": {
    "strings": {
      "s.js.coverSaved": "Обкладинку збережено",
      "s.js.coverRemoved": "Обкладинку вилучено",
      "s.js.coverHint": "Заповнює кнопку гри на телефоні; найкраще пасує вертикальне зображення."
    },
    "catalog": {
      "Your own picture for a game's button": "Власне зображення для кнопки гри"
    }
  },
  "hi": {
    "strings": {
      "s.js.coverSaved": "कवर सहेजा गया",
      "s.js.coverRemoved": "कवर हटाया गया",
      "s.js.coverHint": "यह फ़ोन पर गेम के बटन को भर देती है; खड़ी तस्वीर सबसे अच्छी बैठती है।"
    },
    "catalog": {
      "Your own picture for a game's button": "गेम के बटन के लिए आपकी अपनी तस्वीर"
    }
  },
  "cs": {
    "strings": {
      "s.js.coverSaved": "Obal uložen",
      "s.js.coverRemoved": "Obal odebrán",
      "s.js.coverHint": "Vyplní tlačítko hry v telefonu; nejlépe se hodí obrázek na výšku."
    },
    "catalog": {
      "Your own picture for a game's button": "Vlastní obrázek na tlačítko hry"
    }
  },
  "ar": {
    "strings": {
      "s.js.coverSaved": "تم حفظ الغلاف",
      "s.js.coverRemoved": "تمت إزالة الغلاف",
      "s.js.coverHint": "تملأ زر اللعبة على الهاتف؛ الصورة الطولية هي الأنسب."
    },
    "catalog": {
      "Your own picture for a game's button": "صورتك الخاصة لزر لعبة"
    }
  },
  "zh-Hant": {
    "strings": {
      "s.js.coverSaved": "封面已儲存",
      "s.js.coverRemoved": "封面已移除",
      "s.js.coverHint": "圖片會填滿手機上的遊戲按鈕；直向圖片效果最好。"
    },
    "catalog": {
      "Your own picture for a game's button": "為遊戲按鈕設定自己的圖片"
    }
  }
}));
