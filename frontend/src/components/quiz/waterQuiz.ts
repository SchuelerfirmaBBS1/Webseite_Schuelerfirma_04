// Questions of the water quiz (Lastenheft item 6, issue #5), taken over unchanged from the team's
// "Wasserspiel-Quiz" (HTML file on the TaskCards board, 2026-12-17). Plain data, no logic.

/** One multiple choice question with exactly one correct answer */
export interface QuizQuestion {
  question: string
  /** Topic shown above the question */
  topic: string
  /** The answers, shown in this order (A, B, C, D) */
  options: readonly string[]
  /** Index of the correct answer in `options` */
  correct: number
  /** Short explanation shown after checking the answer */
  explanation: string
}

export const WATER_QUIZ: readonly QuizQuestion[] = [
  {
    question: 'Welcher Ozean ist der größte der Erde?',
    topic: 'Meere',
    options: ['Indischer Ozean', 'Atlantischer Ozean', 'Pazifischer Ozean', 'Arktischer Ozean'],
    correct: 2,
    explanation: 'Der Pazifik bedeckt rund ein Drittel der Erdoberfläche – mehr als alle Landflächen zusammen.',
  },
  {
    question: 'Wie viel Prozent der Erdoberfläche sind mit Wasser bedeckt?',
    topic: 'Meere',
    options: ['51 %', '61 %', '71 %', '81 %'],
    correct: 2,
    explanation: 'Etwa 71 % der Erdoberfläche sind Wasser. Davon sind rund 97 % Salzwasser.',
  },
  {
    question: 'Wie tief ist der Marianengraben an seiner tiefsten Stelle (Challengertief)?',
    topic: 'Meere',
    options: ['ca. 25 km', 'ca. 3.800 km', 'ca. 11.000 m', 'ca. 1.500 m'],
    correct: 2,
    explanation: 'Das Challengertief liegt bei knapp 11.000 m. Der Mount Everest würde darin komplett verschwinden.',
  },
  {
    question: 'Welches ist das größte Korallenriff auf der Erde?',
    topic: 'Meere',
    options: ['Ningaloo Reef', 'Amazonas Reef', 'Great Barrier Reef', 'Großes Asienriff'],
    correct: 2,
    explanation: 'Das Great Barrier Reef vor Australien ist über 2.000 km lang und vom Weltall aus zu erkennen.',
  },
  {
    question: 'Welches Meer hat den höchsten Salzgehalt?',
    topic: 'Meere',
    options: ['Totes Meer', 'Mittelmeer', 'Schwarzes Meer', 'Nordsee'],
    correct: 0,
    explanation: 'Das Tote Meer (eigentlich ein Salzsee) hat rund 30 % Salzgehalt. Die Weltmeere liegen bei etwa 3,5 %.',
  },
  {
    question: 'Welches Tier ist das größte im Ozean?',
    topic: 'Meere',
    options: ['Walhai', 'Blauwal', 'Riesenkrake', 'Mantarochen'],
    correct: 1,
    explanation: 'Der Blauwal wird bis zu 30 m lang und ist das größte Tier, das je gelebt hat. Der Walhai ist der größte Fisch.',
  },
  {
    question: 'Welche Farbe des Lichts dringt am tiefsten ins Meer?',
    topic: 'Meere',
    options: ['Rot', 'Grün', 'Blau', 'Gelb'],
    correct: 2,
    explanation: 'Wasser schluckt rotes Licht schon in den ersten Metern. Blaues Licht dringt am tiefsten ein.',
  },
  {
    question: 'Warum erscheint das Meer blau?',
    topic: 'Meere',
    options: ['Weil es den Himmel reflektiert', 'Weil Wasser Licht absorbiert und Blau am tiefsten eindringt', 'Wegen des Salzgehalts', 'Wegen der Wellenbewegung'],
    correct: 1,
    explanation: 'Wasser absorbiert die langwelligen Farben wie Rot. Übrig bleibt vor allem blaues Licht. Die Spiegelung des Himmels spielt nur eine kleine Rolle.',
  },
  {
    question: 'Wie viele Tiere sterben jährlich am Plastikmüll im Meer?',
    topic: 'Plastik im Meer',
    options: ['ca. 1,5 Millionen', 'ca. 10.000', 'ca. 100 Millionen', 'ca. 100.000'],
    correct: 0,
    explanation: 'Schätzungen zufolge sterben jedes Jahr über eine Million Seevögel und rund 100.000 Meeressäuger an Plastikmüll.',
  },
  {
    question: 'Wie viel Prozent des Meeresmülls besteht aus Plastik?',
    topic: 'Plastik im Meer',
    options: ['20 %', '40 %', '60 %', '80 %'],
    correct: 3,
    explanation: 'Plastik macht nach gängigen Schätzungen rund drei Viertel bis 80 % des Mülls im Meer aus.',
  },
  {
    question: 'Wie lange dauert es, bis eine Plastikflasche im Meer vollständig zersetzt ist?',
    topic: 'Plastik im Meer',
    options: ['50 Jahre', '100 Jahre', '450 Jahre', '1.000 Jahre'],
    correct: 2,
    explanation: 'Eine PET-Flasche braucht nach häufig genannten Schätzungen etwa 450 Jahre. Sie verschwindet dabei nicht, sondern zerfällt in immer kleinere Teile – Mikroplastik.',
  },
  {
    question: 'Was ist der „Great Pacific Garbage Patch“?',
    topic: 'Plastik im Meer',
    options: ['eine Insel im Pazifik', 'eine Meeresströmung', 'ein riesiges Plastikmüllfeld', 'ein Korallenriff'],
    correct: 2,
    explanation: 'Zwischen Hawaii und Kalifornien sammeln Meeresströmungen Plastik in einem riesigen Strudel. Es ist keine feste Insel, sondern eine Suppe aus vielen Teilchen.',
  },
  {
    question: 'Wie groß ist der größte Müllstrudel im Meer?',
    topic: 'Plastik im Meer',
    options: ['so groß wie Niedersachsen', 'so groß wie Deutschland', 'so groß wie Mitteleuropa', 'so groß wie Europa und Asien zusammen'],
    correct: 2,
    explanation: 'Der Great Pacific Garbage Patch erstreckt sich nach Schätzungen über rund 1,6 Millionen km² – etwa viereinhalbmal so groß wie Deutschland.',
  },
  {
    question: 'Woher stammt Mikroplastik in Deutschland hauptsächlich?',
    topic: 'Plastik & Umwelt',
    options: ['Reifenabrieb', 'Plastikflaschen', 'Kosmetikprodukte', 'Bekleidung'],
    correct: 0,
    explanation: 'Reifenabrieb ist laut Fraunhofer-Institut die größte Quelle für Mikroplastik in Deutschland – weit vor Kosmetik oder Kleidung.',
  },
  {
    question: 'Wie viel Gramm Plastikteilchen nimmt ein Mensch pro Woche durchschnittlich auf?',
    topic: 'Plastik & Umwelt',
    options: ['1 Gramm', '5 Gramm', '10 Gramm', '50 Gramm'],
    correct: 1,
    explanation: 'Eine WWF-Studie von 2019 schätzte bis zu 5 g pro Woche – etwa so viel wie eine Kreditkarte. Neuere Studien kommen auf deutlich weniger.',
  },
  {
    question: 'Welche Chemikalie aus Sonnencremes schadet Korallenriffen besonders?',
    topic: 'Plastik & Umwelt',
    options: ['Chlor', 'Fluorid', 'Paracetamol', 'Oxybenzon'],
    correct: 3,
    explanation: 'Oxybenzon fördert die Korallenbleiche. Hawaii hat Sonnencremes mit diesem Stoff deshalb verboten.',
  },
  {
    question: 'Welcher ist der längste Fluss Deutschlands, der ausschließlich in Deutschland fließt?',
    topic: 'Flüsse',
    options: ['Elbe', 'Donau', 'Rhein', 'Weser'],
    correct: 3,
    explanation: 'Die Weser fließt (mit ihrem Quellfluss Werra) nur durch Deutschland. Elbe, Donau und Rhein fließen auch durch andere Länder.',
  },
  {
    question: 'Wie nennt man den verzweigten Übergangsbereich zwischen einem Fluss und dem Meer?',
    topic: 'Flüsse',
    options: ['Delta', 'Flussendung', 'Schleuse', 'Ästuar'],
    correct: 0,
    explanation: 'Im Delta verzweigt sich der Fluss in viele Arme, wie beim Nil. Ein Ästuar ist dagegen eine trichterförmige Mündung, wie bei der Elbe.',
  },
  {
    question: 'Was ist ein typisches Merkmal eines natürlichen Flusses?',
    topic: 'Flüsse',
    options: ['Er fließt schnurgerade.', 'Er hat viele Kurven und Mäander (Schlingen).', 'Er hat immer dieselbe Breite.', 'Er besitzt keine Ufervegetation.'],
    correct: 1,
    explanation: 'Natürliche Flüsse schlängeln sich in Mäandern durch die Landschaft. Begradigte Flüsse sind fast immer vom Menschen gemacht.',
  },
  {
    question: 'Was passiert bei einer Überdüngung von Flüssen durch Nitrate und Phosphate?',
    topic: 'Flüsse',
    options: ['Das Wasser wird klarer.', 'Fische vermehren sich stärker.', 'Die Strömung wird langsamer.', 'Es kommt zu übermäßigem Algenwachstum.'],
    correct: 3,
    explanation: 'Nitrate und Phosphate düngen Algen. Sterben diese ab, wird beim Abbau Sauerstoff verbraucht – im schlimmsten Fall sterben Fische.',
  },
]
