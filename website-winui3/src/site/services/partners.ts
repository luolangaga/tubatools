import classSoftwareHubLogo from '../../assets/site/partners/classsoftwarehub.png';
import nexBoxDarkLogo from '../../assets/site/partners/nexbox-dark.png';
import nexBoxLightLogo from '../../assets/site/partners/nexbox-light.png';

export interface Partner {
  id: string;
  name: string;
  domain: string;
  url: string;
  logo: string;
  /** Optional light-on-dark variant; falls back to `logo` when omitted. */
  logoDark?: string;
}

// Add one entry per partner. Logos live in src/assets/site/partners.
export const partners: Partner[] = [
  {
    id: 'classsoftwarehub',
    name: 'ClassSoftwareHub',
    domain: 'classsoftwarehub.cn',
    url: 'https://classsoftwarehub.cn',
    logo: classSoftwareHubLogo,
  },
  {
    id: 'nexbox',
    name: '新境盒 NexBox',
    domain: 'nexbox.top',
    url: 'https://nexbox.top',
    logo: nexBoxDarkLogo,
    logoDark: nexBoxLightLogo,
  },
];
