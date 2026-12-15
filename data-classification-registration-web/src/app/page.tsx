// import { useRouter } from 'next/navigation';
// import { env } from 'next-runtime-env';
// import React from 'react';

// type Props = {};

// // biome-ignore lint/correctness/noEmptyPattern: <explanation>
// export default function Home({ }: Props) {

//   return <>1</>;
// }

import { redirect } from 'next/navigation';

export default function Home() {
  redirect('/applications/home');
}
