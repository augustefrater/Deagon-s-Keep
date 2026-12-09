import {
  Tab as AriaTab,
  TabList as AriaTabList,
  TabPanel as AriaTabPanel,
  Tabs as AriaTabs,
  type TabListProps,
  type TabPanelProps,
  type TabProps,
  type TabsProps,
} from 'react-aria-components';

/**
 * Onglets de la charte (fiche de personnage, panneau Journal / Pions / Actions).
 * React Aria fournit le motif ARIA complet : flèches, Début/Fin, `aria-selected`,
 * liaison onglet ↔ panneau. Le style s'appuie sur ses attributs `data-*`.
 */
export function Tabs({
  className,
  ...props
}: Omit<TabsProps, 'className'> & { className?: string }) {
  return <AriaTabs {...props} className={['dk-tabs', className].filter(Boolean).join(' ')} />;
}

export function TabList<T extends object>(props: Omit<TabListProps<T>, 'className'>) {
  return <AriaTabList {...props} className="dk-tabs__list" />;
}

export function Tab(props: Omit<TabProps, 'className'>) {
  return <AriaTab {...props} className="dk-tabs__tab" />;
}

export function TabPanel(props: Omit<TabPanelProps, 'className'>) {
  return <AriaTabPanel {...props} className="dk-tabs__panel" />;
}
