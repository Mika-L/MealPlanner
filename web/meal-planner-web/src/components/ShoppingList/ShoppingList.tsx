import { Fragment, useId, useLayoutEffect, useRef, useState } from 'react'

import {
  ingredientCategories,
  ingredientCategoryLabels,
  type ShoppingList as ShoppingListData,
  type ShoppingListItem,
} from '../../api/types'

interface ShoppingListProps {
  list: ShoppingListData
}

export function ShoppingList({ list }: ShoppingListProps) {
  const [checkedItems, setCheckedItems] = useState<string[]>([])
  const aislePrefix = useId()

  const toggleItem = (name: string) => {
    setCheckedItems((current) =>
      current.includes(name) ? current.filter((item) => item !== name) : [...current, name],
    )
  }

  // Un bloc par rayon, dans l'ordre du parcours en magasin ; les rayons sans achat disparaissent.
  const sections = ingredientCategories
    .map((category) => ({
      category,
      items: list.toBuy.filter((item) => item.category === category),
    }))
    .filter((section) => section.items.length > 0)

  return (
    <div className="shopping__panel">
      <h2>Liste de courses</h2>

      {list.toBuy.length === 0 ? (
        <p className="shopping__hint">Rien à acheter : le frigo couvre tout le planning.</p>
      ) : (
        sections.map((section) => (
          <Fragment key={section.category}>
            <h3 id={aislePrefix + section.category} className="shopping__category">
              {ingredientCategoryLabels[section.category]}
            </h3>
            <ul className="shopping__items" aria-labelledby={aislePrefix + section.category}>
              {section.items.map((item) => (
                <ShoppingRow
                  key={item.name}
                  item={item}
                  checked={checkedItems.includes(item.name)}
                  onToggle={() => toggleItem(item.name)}
                />
              ))}
            </ul>
          </Fragment>
        ))
      )}

      {list.alreadyAvailable.length > 0 && (
        <>
          <h3>Déjà au frigo</h3>
          <ul className="shopping__items shopping__items--available">
            {list.alreadyAvailable.map((item) => (
              <li key={item.name} className="shopping__available">
                {item.name}
              </li>
            ))}
          </ul>
        </>
      )}
    </div>
  )
}

interface ShoppingRowProps {
  item: ShoppingListItem
  checked: boolean
  onToggle: () => void
}

function ShoppingRow({ item, checked, onToggle }: ShoppingRowProps) {
  const cellRef = useRef<HTMLSpanElement>(null)
  const chipsRef = useRef<HTMLUListElement>(null)
  const [fits, setFits] = useState(true)
  const [expanded, setExpanded] = useState(false)

  const count = item.usedBy.length

  // Les pastilles recettes restent sur la ligne tant qu'elles y tiennent, sinon repliées derrière un
  // compteur dépliable. La rangée de pastilles reste dans le DOM une fois repliée (hors flux) : elle
  // donne toujours la largeur naturelle de la rangée complète, si bien que la mesure reste juste
  // après un redimensionnement. La cellule, elle, occupe la place restante indépendamment de son
  // contenu (flex-basis 0) : les deux grandeurs comparées ne dépendent pas de la décision prise.
  useLayoutEffect(() => {
    const measure = () => {
      const cell = cellRef.current
      const chips = chipsRef.current
      if (cell === null || chips === null) {
        return
      }

      setFits(chips.scrollWidth <= cell.clientWidth)
    }

    measure()
    window.addEventListener('resize', measure)
    return () => window.removeEventListener('resize', measure)
  }, [item.usedBy])

  return (
    <li>
      <div className="shopping__line">
        <label className="shopping__item">
          <input type="checkbox" checked={checked} onChange={onToggle} />
          <span className={checked ? 'shopping__name shopping__name--done' : 'shopping__name'}>
            {item.name}
          </span>
        </label>

        <span
          className={fits ? 'shopping__used-by' : 'shopping__used-by shopping__used-by--folded'}
          ref={cellRef}
        >
          <ul
            ref={chipsRef}
            className={fits ? 'shopping__recipes' : 'shopping__recipes shopping__recipes--folded'}
            aria-hidden={!fits}
            aria-label={fits ? `Recettes utilisant ${item.name}` : undefined}
          >
            {item.usedBy.map((recipe) => (
              <li key={recipe} className="shopping__recipe">
                {recipe}
              </li>
            ))}
          </ul>
          {!fits && (
            <button
              type="button"
              className="shopping__toggle"
              aria-expanded={expanded}
              title={item.usedBy.join(', ')}
              onClick={() => setExpanded(!expanded)}
            >
              {count > 1 ? `${count} recettes` : `${count} recette`}
              <span className="shopping__chevron" aria-hidden="true">
                ▾
              </span>
            </button>
          )}
        </span>
      </div>

      {!fits && expanded && (
        <ul
          className="shopping__recipes shopping__recipes--expanded"
          aria-label={`Recettes utilisant ${item.name}`}
        >
          {item.usedBy.map((recipe) => (
            <li key={recipe} className="shopping__recipe">
              {recipe}
            </li>
          ))}
        </ul>
      )}
    </li>
  )
}
