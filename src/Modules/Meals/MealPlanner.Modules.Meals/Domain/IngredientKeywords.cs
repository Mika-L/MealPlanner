namespace MealPlanner.Modules.Meals.Domain;

/// <summary>
/// Vocabulaire de courses : mots-clés reconnus dans un nom d'ingrédient, par rayon.
/// Table maintenue à la main et consommée par <see cref="IngredientCategorizer"/>, qui la normalise
/// (casse/accents) et la trie par longueur décroissante — un mot-clé plus précis (« lait de coco »)
/// l'emporte donc toujours sur un mot-clé plus court (« lait ») sans ordre manuel à maintenir.
/// Les accents sont conservés ici pour la lisibilité ; ils n'ont aucun effet sur la correspondance.
/// <para>
/// Deux formes sont nécessaires en double : les pluriels (correspondance par mot entier, « tomates »
/// ne dérive pas de « tomate ») et les ligatures « œ »/« oe » (que la normalisation Unicode ne décompose pas).
/// « pâte » et « pâté » ne sont volontairement pas listés seuls : ils se normalisent en un seul mot
/// (« pate ») et ne désignent pas le même rayon — seules les formes qualifiées le sont.
/// </para>
/// </summary>
internal static class IngredientKeywords
{
    /// <summary>Mots-clés par rayon. <see cref="IngredientCategory.Other"/> est le repli : il n'en a aucun.</summary>
    public static readonly IReadOnlyDictionary<IngredientCategory, string[]> ByCategory =
        new Dictionary<IngredientCategory, string[]>
        {
            [IngredientCategory.FruitsAndVegetables] =
            [
                // Légumes
                "ail", "gousse d'ail", "artichaut", "artichauts", "asperge", "asperges",
                "aubergine", "aubergines", "avocat", "avocats", "batavia", "betterave", "betteraves",
                "blette", "blettes", "brocoli", "brocolis", "butternut", "carotte", "carottes",
                "céleri", "céleri-rave", "champignon", "champignons", "champignon de Paris",
                "cèpe", "cèpes", "girolle", "girolles", "pleurote", "chou", "choux", "chou-fleur",
                "chou fleur", "chou rouge", "chou blanc", "chou vert", "chou chinois",
                "choux de Bruxelles", "citrouille", "concombre", "concombres", "cornichon frais",
                "courge", "courgette", "courgettes", "cresson", "crudités", "échalote", "échalotes",
                "endive", "endives", "épi de maïs", "maïs frais", "épinard", "épinards", "fenouil",
                "fève", "fèves", "haricot vert", "haricots verts", "haricot beurre", "laitue",
                "légume", "légumes", "mâche", "navet", "navets", "oignon", "oignons", "oignon rouge",
                "panais", "patate douce", "patates douces", "petit pois", "petits pois", "pois",
                "pois gourmands", "poireau", "poireaux", "poivron", "poivrons", "pomme de terre",
                "pommes de terre", "potimarron", "potiron", "pousse de soja", "pousse d'épinard",
                "radis", "roquette", "rutabaga", "salade", "salade verte", "sucrine", "tomate",
                "tomates", "tomate cerise", "tomates cerises", "topinambour",

                // Fruits
                "abricot", "abricots", "ananas", "banane", "bananes", "brugnon", "cassis", "cerise",
                "cerises", "citron", "citron vert", "clémentine", "clémentines", "coing", "datte",
                "dattes", "figue", "figues", "fraise", "fraises", "framboise", "framboises",
                "fruit", "fruits", "fruits rouges", "fruit de la passion", "goyave", "grenade",
                "groseille", "groseilles", "kaki", "kiwi", "kiwis", "litchi", "mandarine", "mangue",
                "melon", "mirabelle", "mûre", "mûres", "myrtille", "myrtilles", "nectarine",
                "noix de coco fraîche", "orange", "oranges", "pamplemousse", "papaye", "pastèque",
                "pêche", "pêches", "poire", "poires", "pomme", "pommes", "prune", "prunes",
                "quetsche", "raisin", "raisins", "rhubarbe",

                // Herbes et aromates frais
                "aneth", "basilic", "cerfeuil", "ciboulette", "citronnelle", "coriandre", "estragon",
                "herbes", "fines herbes", "herbes fraîches", "gingembre", "laurier", "menthe",
                "origan frais", "persil", "piment frais", "romarin", "sauge", "thym",
            ],
            [IngredientCategory.MeatAndFish] =
            [
                // Boucherie
                "agneau", "aile de poulet", "andouillette", "bavette", "blanc de poulet",
                "blanquette", "bœuf", "boeuf", "boudin", "boudin noir", "bourguignon", "brochette",
                "canard", "chair à saucisse", "chipolata", "chipolatas", "côte de bœuf",
                "côte de porc", "côtelette", "côtelettes d'agneau", "cuisse de canard",
                "cuisse de poulet", "dinde", "échine de porc", "entrecôte", "escalope",
                "escalope de dinde", "escalope de veau", "faux-filet", "filet", "filet de poulet",
                "filet mignon", "foie de veau", "gigot", "gigot d'agneau", "lapin", "magret",
                "magret de canard", "merguez", "onglet", "paupiette", "paupiettes", "pintade",
                "porc", "poulet", "rôti", "rôti de bœuf", "rôti de porc", "rumsteck", "saucisse",
                "saucisses", "saucisse de Toulouse", "steak", "steak haché", "travers de porc",
                "veau", "viande", "viande hachée",

                // Charcuterie
                "bacon", "bresaola", "chorizo", "coppa", "foie gras", "jambon", "jambon blanc",
                "jambon cru", "jambon fumé", "jambon de Bayonne", "lardon", "lardons", "mortadelle",
                "pancetta", "pâté de campagne", "pâté en croûte", "poitrine fumée", "rillettes",
                "saucisson", "terrine",

                // Poissonnerie
                "anchois", "bar", "bulot", "cabillaud", "calamar", "colin",
                "coquille saint-jacques", "noix de saint-jacques", "saint-jacques", "crabe",
                "crevette", "crevettes", "dorade", "encornet", "filet de poisson", "fruits de mer",
                "gambas", "hareng", "homard", "huître", "huîtres", "langoustine", "langoustines",
                "lieu noir", "limande", "lotte", "maquereau", "merlu", "morue", "moule", "moules",
                "pavé de saumon", "poisson", "poulpe", "raie", "sardine", "sardines", "saumon",
                "saumon fumé", "sole", "surimi", "thon", "truite",
            ],
            [IngredientCategory.Dairy] =
            [
                // Lait, crème, beurre, œufs
                "lait", "lait entier", "lait demi-écrémé", "lait écrémé", "lait d'amande",
                "lait d'avoine", "lait de riz", "lait de soja", "crème", "crème fraîche",
                "crème liquide", "crème entière", "crème épaisse", "crème fleurette", "crème dessert",
                "crème anglaise", "beurre", "beurre doux", "beurre demi-sel", "beurre salé",
                "margarine", "œuf", "œufs", "oeuf", "oeufs",

                // Yaourts et fromages frais
                "yaourt", "yaourts", "yaourt grec", "yaourt nature", "fromage blanc", "petit-suisse",
                "petits-suisses", "faisselle", "skyr", "mascarpone", "ricotta",

                // Fromages
                "fromage", "fromage râpé", "fromage de chèvre", "mozzarella", "burrata", "parmesan",
                "pecorino", "gruyère", "emmental", "comté", "beaufort", "cantal", "tomme", "chèvre",
                "feta", "brie", "camembert", "reblochon", "raclette", "munster", "maroilles",
                "saint-nectaire", "roquefort", "bleu", "gorgonzola", "mimolette", "cheddar",
                "halloumi",

                // Rayon frais : pâtes à dérouler, levure de boulangerie
                "pâte brisée", "pâte sablée", "pâte feuilletée", "pâte à tarte", "pâte à pizza",
                "pâte à crêpes", "levure fraîche",
            ],
            [IngredientCategory.SavoryGrocery] =
            [
                // Huiles, vinaigres et condiments
                "huile", "huile d'olive", "huile de colza", "huile de noix", "huile de sésame",
                "huile de tournesol", "vinaigre", "vinaigre balsamique", "vinaigre de cidre",
                "vinaigre de riz", "vinaigre de vin", "vinaigrette", "moutarde", "moutarde de Dijon",
                "mayonnaise", "ketchup", "sauce", "sauce barbecue", "sauce soja", "sauce tomate",
                "sauce worcestershire", "coulis de tomate", "concentré de tomate", "purée de tomate",
                "passata", "tomate pelée", "tomates pelées", "tabasco", "harissa", "pesto",
                "tapenade", "cornichon", "cornichons", "câpre", "câpres", "olive", "olives",
                "olive noire", "olive verte", "bouillon", "bouillon cube", "fond de veau",

                // Féculents et céréales
                "riz", "riz arborio", "riz basmati", "riz complet", "riz thaï", "quinoa", "boulgour",
                "semoule", "couscous", "polenta", "pâtes", "spaghetti", "spaghettis", "penne",
                "tagliatelle", "tagliatelles", "farfalle", "fusilli", "lasagne", "lasagnes",
                "macaroni", "coquillette", "coquillettes", "vermicelle", "vermicelles", "nouille",
                "nouilles", "nouilles de riz", "ramen", "gnocchi", "blé", "orge", "avoine",
                "flocon d'avoine", "flocons d'avoine", "sarrasin", "épeautre", "millet", "chapelure",
                "croûton", "croûtons",

                // Légumineuses et conserves
                "lentille", "lentilles", "lentilles corail", "pois chiche", "pois chiches", "haricot",
                "haricots", "haricot blanc", "haricots blancs", "haricot rouge", "haricots rouges",
                "flageolet", "flageolets", "pois cassé", "pois cassés", "conserve", "thon en boîte",
                "thon en conserve", "sardine en boîte", "maïs",

                // Épices et aides culinaires
                "sel", "fleur de sel", "gros sel", "poivre", "poivre noir", "curry", "pâte de curry",
                "cumin", "paprika", "curcuma", "muscade", "noix de muscade", "safran",
                "cannelle en bâton", "herbes de provence", "épice", "épices", "piment",
                "piment d'Espelette", "piment de Cayenne", "ras el hanout", "garam masala",
                "quatre-épices", "origan", "graine de fenouil", "ail en poudre", "oignon frit",
                "oignons frits", "gingembre moulu",

                // Cuisine du monde
                "lait de coco", "crème de coco", "tortilla", "tortillas", "wrap", "galette de riz",
                "feuille de brick", "nem", "nems", "nuoc-mâm", "sauce nuoc-mâm", "wasabi", "miso",
                "tahini", "houmous",

                // Apéritif, fruits secs et graines
                "chips", "biscuit apéritif", "cacahuète", "cacahuètes", "noix de cajou", "amande",
                "amandes", "noix", "noisette", "noisettes", "pistache", "pistaches", "pignon",
                "pignons", "graine de courge", "graines de courge", "graine de tournesol",
                "graines de tournesol", "sésame", "graine de sésame", "chia", "graine de chia", "lin",
                "graine de lin",
            ],
            [IngredientCategory.SweetGrocery] =
            [
                // Aide à la pâtisserie
                "sucre", "sucre glace", "sucre en poudre", "sucre roux", "sucre vanillé",
                "cassonade", "vergeoise", "farine", "farine de blé", "maïzena", "fécule",
                "fécule de maïs", "levure", "levure chimique", "levure de boulanger", "bicarbonate",
                "gélatine", "agar-agar", "chocolat", "chocolat noir", "chocolat au lait",
                "chocolat blanc", "pépite de chocolat", "pépites de chocolat", "cacao",
                "cacao en poudre", "vanille", "extrait de vanille", "gousse de vanille", "cannelle",
                "praliné", "amande en poudre", "poudre d'amande", "amande effilée", "amandes effilées",
                "pâte d'amande", "noix de coco râpée", "lait concentré", "lait concentré sucré",
                "lait en poudre", "eau de fleur d'oranger", "rhum pâtissier", "colorant alimentaire",
                "nappage", "crème pâtissière", "crème de marron",

                // Petit-déjeuner et douceurs
                "miel", "confiture", "marmelade", "pâte à tartiner", "beurre de cacahuète",
                "sirop d'érable", "sirop d'agave", "céréales", "barre de céréales", "muesli",
                "granola", "biscuit", "biscuits", "cookie", "cookies", "madeleine", "madeleines",
                "spéculoos", "boudoir", "petit-beurre", "sablé", "sablés", "gaufre", "gaufres",
                "compote", "compote de pomme", "fruits secs", "raisin sec", "raisins secs",
                "abricot sec", "abricots secs", "pruneau", "pruneaux", "bonbon", "bonbons",
                "guimauve",
            ],
            [IngredientCategory.Bakery] =
            [
                "pain", "baguette", "pain de mie", "pain complet", "pain de campagne",
                "pain aux céréales", "pain de seigle", "pain grillé", "biscotte", "biscottes",
                "brioche", "croissant", "croissants", "pain au chocolat", "chocolatine",
                "pain aux raisins", "chouquette", "chouquettes", "pita", "pain pita", "naan",
                "pain burger", "pain hamburger", "crêpe", "crêpes", "blinis", "pain d'épices",
                "fougasse", "focaccia",
            ],
            [IngredientCategory.Frozen] =
            [
                "surgelé", "surgelés", "surgelée", "surgelées", "glace", "glaces", "glace vanille",
                "glace au chocolat", "crème glacée", "sorbet", "sorbets", "glaçon", "glaçons",
                "petits pois surgelés", "haricots verts surgelés", "épinards surgelés",
                "brocolis surgelés", "légumes surgelés", "poêlée de légumes", "fruits rouges surgelés",
                "framboises surgelées", "herbes surgelées", "frite", "frites", "pommes noisettes",
                "poisson pané", "bâtonnet de poisson", "nugget", "nuggets", "cordon bleu",
                "pizza surgelée",
            ],
            [IngredientCategory.Beverages] =
            [
                "eau", "eau gazeuse", "eau minérale", "eau pétillante", "jus", "jus d'orange",
                "jus de pomme", "jus de raisin", "jus de fruits", "nectar", "soda", "cola",
                "limonade", "thé glacé", "sirop", "sirop de grenadine", "smoothie", "café",
                "café moulu", "café en grains", "capsule de café", "dosette", "thé", "thé vert",
                "thé noir", "tisane", "infusion", "chocolat en poudre", "chocolat chaud", "chicorée",
                // Les alcools de cuisine s'achètent au rayon boissons (le vin blanc d'un risotto).
                "vin", "vin blanc", "vin rouge", "vin rosé", "bière", "cidre", "champagne",
                "crémant", "rhum", "whisky", "vodka", "cognac", "porto",
            ],
        };
}
