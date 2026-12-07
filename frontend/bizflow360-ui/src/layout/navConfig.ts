import type { NavSection } from '../types';

export const navSections: NavSection[] = [
  {
    title: 'Workspace',
    items: [
      {
        label: 'Dashboard',
        path: '/',
        iconName: 'LayoutDashboard',
      },
      {
        label: 'Organizations',
        path: '/organizations',
        iconName: 'Building2',
      },
      {
        label: 'Branches',
        path: '/branches',
        iconName: 'GitBranch',
      },
      {
        label: 'Settings',
        path: '/settings',
        iconName: 'Settings',
      },
    ],
  },
  {
    title: 'Business Modules',
    items: [
      {
        label: 'Garage Management',
        path: '/garage',
        iconName: 'Wrench',
      },
      {
        label: 'Customers',
        path: '/customers',
        iconName: 'Users',
      },
      {
        label: 'Inventory',
        path: '#inventory-coming-soon',
        iconName: 'Package',
        badge: 'Coming Soon',
        comingSoon: true,
      },
      {
        label: 'Reports',
        path: '#reports-coming-soon',
        iconName: 'BarChart3',
        badge: 'Coming Soon',
        comingSoon: true,
      },
    ],
  },
];
