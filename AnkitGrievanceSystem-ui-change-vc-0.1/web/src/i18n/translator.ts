import { englishOverrides, hindiTranslations, statusTranslations, type Language } from './translations';

const reverseHindiTranslations = Object.entries(hindiTranslations).reduce<Record<string, string>>((result, [english, hindi]) => {
  if (!result[hindi]) result[hindi] = english;
  return result;
}, {});

function preserveWhitespace(source: string, translated: string) {
  const leading = source.match(/^\s*/)?.[0] ?? '';
  const trailing = source.match(/\s*$/)?.[0] ?? '';
  return `${leading}${translated}${trailing}`;
}

function translateDynamic(trimmed: string, language: Language): string | null {
  if (language === 'en') return null;

  const normalizedStatus = trimmed.replaceAll(' ', '_').toUpperCase();
  if (statusTranslations[normalizedStatus]) return statusTranslations[normalizedStatus];

  let match = trimmed.match(/^Page\s+(\d+)\s+of\s+(\d+)$/i);
  if (match) return `पृष्ठ ${match[1]} / ${match[2]}`;

  match = trimmed.match(/^Showing\s+(\d+)\s*[–-]\s*(\d+)\s+of\s+(\d+)$/i);
  if (match) return `${match[3]} में से ${match[1]}–${match[2]} दिखाए जा रहे हैं`;

  match = trimmed.match(/^Showing\s+(\d+)\s+records?$/i);
  if (match) return `${match[1]} रिकॉर्ड दिखाए जा रहे हैं`;

  match = trimmed.match(/^Total:\s*(\d+)$/i);
  if (match) return `कुल: ${match[1]}`;

  match = trimmed.match(/^Development OTP:\s*(.+)$/i);
  if (match) return `विकास ओटीपी: ${match[1]}`;

  match = trimmed.match(/^Welcome,\s*(.+)$/i);
  if (match) return `स्वागत है, ${match[1]}`;

  match = trimmed.match(/^Last updated\s*(.+)$/i);
  if (match) return `अंतिम अपडेट ${match[1]}`;

  match = trimmed.match(/^Select\s+(.+)$/i);
  if (match) {
    const noun = hindiTranslations[match[1]] ?? match[1];
    return `${noun} चुनें`;
  }

  match = trimmed.match(/^Help:\s*(.+)$/i);
  if (match) return `सहायता: ${hindiTranslations[match[1]] ?? match[1]}`;

  match = trimmed.match(/^Total file size exceeds the (\d+) MB limit \(current: ([\d.]+) MB\)\.$/i);
  if (match) return `कुल फ़ाइल आकार ${match[1]} एमबी सीमा से अधिक है (वर्तमान: ${match[2]} एमबी)।`;

  const monthMap: Record<string, string> = {
    Jan: 'जन॰',
    Feb: 'फ़र॰',
    Mar: 'मार्च',
    Apr: 'अप्रै॰',
    Jun: 'जून',
    Jul: 'जुल॰',
    Aug: 'अग॰',
    Sep: 'सित॰',
    Oct: 'अक्टू॰',
    Nov: 'नव॰',
    Dec: 'दिस॰',
    January: 'जनवरी',
    February: 'फ़रवरी',
    March: 'मार्च',
    April: 'अप्रैल',
    May: 'मई',
    June: 'जून',
    July: 'जुलाई',
    August: 'अगस्त',
    September: 'सितंबर',
    October: 'अक्टूबर',
    November: 'नवंबर',
    December: 'दिसंबर',
  };
  if (/\b(?:Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|Jun(?:e)?|Jul(?:y)?|Aug(?:ust)?|Sep(?:tember)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?)\b/.test(trimmed)) {
    return trimmed
      .replace(/\b(January|February|March|April|May|June|July|August|September|October|November|December|Jan|Feb|Mar|Apr|Jun|Jul|Aug|Sep|Oct|Nov|Dec)\b/g, (month) => monthMap[month] ?? month)
      .replace(/\bam\b/gi, 'पूर्वाह्न')
      .replace(/\bpm\b/gi, 'अपराह्न');
  }

  return null;
}

export function translateLiteral(value: string, language: Language): string {
  const trimmed = value.trim();
  if (!trimmed) return value;
  const normalized = trimmed.replace(/\s+/g, ' ');

  if (language === 'hi') {
    const translated = hindiTranslations[normalized] ?? translateDynamic(normalized, language);
    return translated ? preserveWhitespace(value, translated) : value;
  }

  const translated = englishOverrides[normalized] ?? reverseHindiTranslations[normalized];
  return translated ? preserveWhitespace(value, translated) : value;
}
