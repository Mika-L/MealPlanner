import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it } from 'vitest'

import type { ShoppingList as ShoppingListData } from '../../api/types'
import { ShoppingList } from './ShoppingList'

// jsdom ne calcule aucune mise en page (toutes les largeurs valent 0) : on simule la place disponible
// sur la ligne et la largeur naturelle de la rangée de pastilles pour exercer les deux rendus.
function stubWidths(natural: number, available: number) {
  Object.defineProperty(HTMLElement.prototype, 'scrollWidth', { configurable: true, value: natural })
  Object.defineProperty(HTMLElement.prototype, 'clientWidth', {
    configurable: true,
    value: available,
  })
}

afterEach(() => {
  Reflect.deleteProperty(HTMLElement.prototype, 'scrollWidth')
  Reflect.deleteProperty(HTMLElement.prototype, 'clientWidth')
})

function list(overrides: Partial<ShoppingListData> = {}): ShoppingListData {
  return {
    toBuy: [{ name: 'Tomate', category: 'FruitsAndVegetables', usedBy: ['Omelette', 'Soupe'] }],
    alreadyAvailable: [],
    ...overrides,
  }
}

function renderComponent(data: ShoppingListData = list()) {
  const user = userEvent.setup()
  render(<ShoppingList list={data} />)
  return user
}

describe('ShoppingList', () => {
  it('shows the recipe badges on the line when they fit', () => {
    stubWidths(80, 400)
    renderComponent()

    const recipes = screen.getByRole('list', { name: 'Recettes utilisant Tomate' })
    expect(within(recipes).getByText('Omelette')).toBeInTheDocument()
    expect(within(recipes).getByText('Soupe')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /recettes/ })).not.toBeInTheDocument()
  })

  it('folds the badges behind a count that expands them when the line is too narrow', async () => {
    stubWidths(400, 80)
    const user = renderComponent()

    const toggle = screen.getByRole('button', { name: '2 recettes' })
    expect(toggle).toHaveAttribute('aria-expanded', 'false')
    // Les noms restent accessibles d'un survol, sans déplier.
    expect(toggle).toHaveAttribute('title', 'Omelette, Soupe')
    // Replié, rien ne nomme les recettes en dehors du compteur.
    expect(
      screen.queryByRole('list', { name: 'Recettes utilisant Tomate' }),
    ).not.toBeInTheDocument()

    await user.click(toggle)

    const recipes = screen.getByRole('list', { name: 'Recettes utilisant Tomate' })
    expect(within(recipes).getByText('Omelette')).toBeInTheDocument()
    expect(within(recipes).getByText('Soupe')).toBeInTheDocument()
    expect(toggle).toHaveAttribute('aria-expanded', 'true')

    await user.click(toggle)
    expect(
      screen.queryByRole('list', { name: 'Recettes utilisant Tomate' }),
    ).not.toBeInTheDocument()
  })

  it('expands each folded ingredient independently', async () => {
    stubWidths(400, 80)
    const user = renderComponent(
      list({
        toBuy: [
          { name: 'Tomate', category: 'FruitsAndVegetables', usedBy: ['Omelette', 'Soupe'] },
          { name: 'oignon', category: 'FruitsAndVegetables', usedBy: ['Soupe', 'Curry'] },
        ],
      }),
    )

    // La Tomate est la première ligne : on ne déplie qu'elle.
    await user.click(screen.getAllByRole('button', { name: '2 recettes' })[0])

    expect(screen.getByRole('list', { name: 'Recettes utilisant Tomate' })).toBeInTheDocument()
    expect(
      screen.queryByRole('list', { name: 'Recettes utilisant oignon' }),
    ).not.toBeInTheDocument()
  })

  it('keeps the count singular for an ingredient used by a single recipe', () => {
    stubWidths(400, 80)
    renderComponent(
      list({ toBuy: [{ name: 'Safran', category: 'SavoryGrocery', usedBy: ['Risotto'] }] }),
    )

    expect(screen.getByRole('button', { name: '1 recette' })).toBeInTheDocument()
  })

  it('ticks off an item while shopping', async () => {
    const user = renderComponent()

    const checkbox = screen.getByRole('checkbox', { name: 'Tomate' })
    await user.click(checkbox)
    expect(checkbox).toBeChecked()

    await user.click(checkbox)
    expect(checkbox).not.toBeChecked()
  })

  it('lists the fridge ingredients apart from the purchases', () => {
    renderComponent(
      list({
        toBuy: [{ name: 'oignon', category: 'FruitsAndVegetables', usedBy: ['Soupe'] }],
        alreadyAvailable: [{ name: 'œuf', category: 'Dairy', usedBy: ['Omelette'] }],
      }),
    )

    expect(screen.getByRole('heading', { name: 'Déjà au frigo' })).toBeInTheDocument()
    expect(screen.getByText('œuf')).toBeInTheDocument()
    expect(screen.queryByRole('checkbox', { name: 'œuf' })).not.toBeInTheDocument()
  })

  it('groups the purchases by store aisle, in walking order', () => {
    renderComponent(
      list({
        toBuy: [
          { name: 'Tomate', category: 'FruitsAndVegetables', usedBy: ['Soupe'] },
          { name: 'Poulet', category: 'MeatAndFish', usedBy: ['Curry'] },
          { name: 'Sucre', category: 'SweetGrocery', usedBy: ['Gâteau'] },
        ],
      }),
    )

    expect(screen.getAllByRole('heading', { level: 3 }).map((aisle) => aisle.textContent)).toEqual([
      'Fruits & légumes',
      'Viande & poisson',
      'Épicerie sucrée',
    ])

    const meat = screen.getByRole('list', { name: 'Viande & poisson' })
    expect(within(meat).getByRole('checkbox', { name: 'Poulet' })).toBeInTheDocument()
    expect(within(meat).queryByRole('checkbox', { name: 'Tomate' })).not.toBeInTheDocument()
  })

  it('leaves out the aisles with nothing to buy', () => {
    renderComponent(
      list({ toBuy: [{ name: 'Sucre', category: 'SweetGrocery', usedBy: ['Gâteau'] }] }),
    )

    expect(screen.getByRole('heading', { name: 'Épicerie sucrée' })).toBeInTheDocument()
    expect(screen.getAllByRole('heading', { level: 3 })).toHaveLength(1)
  })

  it('keeps the fridge ingredients flat, without aisle headings', () => {
    renderComponent(
      list({
        toBuy: [{ name: 'Sucre', category: 'SweetGrocery', usedBy: ['Gâteau'] }],
        alreadyAvailable: [
          { name: 'œuf', category: 'Dairy', usedBy: ['Omelette'] },
          { name: 'lait', category: 'Dairy', usedBy: ['Crêpes'] },
        ],
      }),
    )

    // Le seul rayon affiché est celui des achats : le frigo n'ouvre pas de « Crèmerie ».
    expect(
      screen.getAllByRole('heading', { level: 3 }).map((heading) => heading.textContent),
    ).toEqual(['Épicerie sucrée', 'Déjà au frigo'])
    expect(screen.getByText('œuf')).toBeInTheDocument()
    expect(screen.getByText('lait')).toBeInTheDocument()
  })

  it('states that nothing needs buying when the fridge covers the plan', () => {
    renderComponent(list({ toBuy: [] }))

    expect(screen.getByText(/Rien à acheter/)).toBeInTheDocument()
  })
})
